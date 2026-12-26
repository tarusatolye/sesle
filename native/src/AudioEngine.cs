using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Sesle
{
    public class AudioDeviceItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool IsDefault { get; set; }
    }

    public class AudioSessionItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public uint ProcessId { get; set; }
        public int Volume { get; set; }
        public bool Muted { get; set; }
        public float Peak { get; set; }
    }

    public class AudioSnapshot
    {
        public int MasterVolume { get; set; }
        public bool MasterMuted { get; set; }
        public float MasterPeak { get; set; }
        public List<AudioDeviceItem> Devices { get; set; }
        public List<AudioSessionItem> Sessions { get; set; }
        public string EqualizerBackend { get; set; }
        public bool EqualizerAvailable { get; set; }
    }

    internal static class AudioEngine
    {
        public static readonly int[] EqFreqs = new[] { 31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 };

        private const uint CLSCTX_ALL = 23;
        private const int eRender = 0;
        private const int eCapture = 1;
        private const int eConsole = 0;
        private const uint DEVICE_STATE_ACTIVE = 1;
        private const uint STGM_READ = 0;

        private static Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
        private static Guid IID_IAudioSessionManager2 = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");
        private static Guid IID_IAudioMeterInformation = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");
        private static PROPERTYKEY PKEY_Device_FriendlyName = new PROPERTYKEY
        {
            fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
            pid = 14
        };

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
        private class PolicyConfigCom { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(int dataFlow, uint dwStateMask, out IMMDeviceCollection ppDevices);
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
            int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);
            int RegisterEndpointNotificationCallback(IntPtr pClient);
            int UnregisterEndpointNotificationCallback(IntPtr pClient);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            int GetCount(out uint pcDevices);
            int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            int Activate(ref Guid iid, uint dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            int OpenPropertyStore(uint stgmAccess, out IPropertyStore ppProperties);
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
            int GetState(out uint pdwState);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPERTYKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPVARIANT
        {
            public ushort vt;
            public ushort wReserved1;
            public ushort wReserved2;
            public ushort wReserved3;
            public IntPtr p;
            public int p2;
        }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            int GetCount(out uint cProps);
            int GetAt(uint iProp, out PROPERTYKEY pkey);
            int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
            int SetValue(ref PROPERTYKEY key, ref PROPVARIANT propvar);
            int Commit();
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr pNotify);
            int UnregisterControlChangeNotify(IntPtr pNotify);
            int GetChannelCount(out uint pnChannelCount);
            int SetMasterVolumeLevel(float fLevelDB, IntPtr pguidEventContext);
            int SetMasterVolumeLevelScalar(float fLevel, IntPtr pguidEventContext);
            int GetMasterVolumeLevel(out float pfLevelDB);
            int GetMasterVolumeLevelScalar(out float pfLevel);
            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, IntPtr pguidEventContext);
            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, IntPtr pguidEventContext);
            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, IntPtr pguidEventContext);
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            int GetAudioSessionControl(IntPtr AudioSessionGuid, uint StreamFlags, out IntPtr SessionControl);
            int GetSimpleAudioVolume(IntPtr AudioSessionGuid, uint StreamFlags, out IntPtr AudioVolume);
            int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);
            int RegisterSessionNotification(IntPtr SessionNotification);
            int UnregisterSessionNotification(IntPtr SessionNotification);
            int RegisterDuckNotification(string sessionID, IntPtr duckNotification);
            int UnregisterDuckNotification(IntPtr duckNotification);
        }

        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            int GetCount(out int SessionCount);
            int GetSession(int SessionCount, out IAudioSessionControl Session);
        }

        [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl
        {
            int GetState(out int pRetVal);
            int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, IntPtr EventContext);
            int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, IntPtr EventContext);
            int GetGroupingParam(out Guid pRetVal);
            int SetGroupingParam(ref Guid Override, IntPtr EventContext);
            int RegisterAudioSessionNotification(IntPtr NewNotifications);
            int UnregisterAudioSessionNotification(IntPtr NewNotifications);
        }

        [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            // Base IAudioSessionControl slots
            int GetState(out int pRetVal);
            int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, IntPtr EventContext);
            int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, IntPtr EventContext);
            int GetGroupingParam(out Guid pRetVal);
            int SetGroupingParam(ref Guid Override, IntPtr EventContext);
            int RegisterAudioSessionNotification(IntPtr NewNotifications);
            int UnregisterAudioSessionNotification(IntPtr NewNotifications);
            // Extended IAudioSessionControl2 slots
            int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            int GetProcessId(out uint pRetVal);
            int IsSystemSoundsSession();
            int SetDuckingPreference(bool optOut);
        }

        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            int SetMasterVolume(float fLevel, IntPtr EventContext);
            int GetMasterVolume(out float pfLevel);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, IntPtr EventContext);
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation
        {
            int GetPeakValue(out float pfPeak);
            int GetMeteringChannelCount(out int pnChannels);
            int GetChannelsPeakValues(int u32ChannelCount, IntPtr afPeakValues);
        }

        [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
        {
            int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
            int GetDeviceFormat(string pszDeviceName, bool bDefault, IntPtr ppFormat);
            int ResetDeviceFormat(string pszDeviceName);
            int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr MixFormat);
            int GetProcessingPeriod(string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
            int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
            int GetShareMode(string pszDeviceName, IntPtr pMode);
            int SetShareMode(string pszDeviceName, IntPtr mode);
            int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
            int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
            int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, int role);
            int SetEndpointVisibility(string wszDeviceId, bool bVisible);
        }

        private static string GetDeviceFriendlyName(IMMDevice dev)
        {
            IPropertyStore store = null;
            try
            {
                if (dev.OpenPropertyStore(STGM_READ, out store) == 0 && store != null)
                {
                    PROPVARIANT pv;
                    if (store.GetValue(ref PKEY_Device_FriendlyName, out pv) == 0)
                    {
                        try
                        {
                            if (pv.vt == 31 && pv.p != IntPtr.Zero) // VT_LPWSTR
                            {
                                string s = Marshal.PtrToStringUni(pv.p);
                                if (!string.IsNullOrEmpty(s)) return s;
                            }
                        }
                        finally
                        {
                            PropVariantClear(ref pv);
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (store != null) Marshal.ReleaseComObject(store);
            }
            return "Audio Output";
        }

        private static void AddDevices(IMMDeviceEnumerator enumr, int dataFlow, string defId, List<AudioDeviceItem> list)
        {
            IMMDeviceCollection col = null;
            try
            {
                if (enumr.EnumAudioEndpoints(dataFlow, DEVICE_STATE_ACTIVE, out col) == 0 && col != null)
                {
                    uint dCount = 0;
                    col.GetCount(out dCount);
                    for (uint i = 0; i < dCount; i++)
                    {
                        IMMDevice dev = null;
                        try
                        {
                            if (col.Item(i, out dev) == 0 && dev != null)
                            {
                                string id;
                                dev.GetId(out id);
                                string name = GetDeviceFriendlyName(dev);
                                list.Add(new AudioDeviceItem
                                {
                                    Id = id ?? "",
                                    Name = name,
                                    IsDefault = string.Equals(id, defId, StringComparison.OrdinalIgnoreCase)
                                });
                            }
                        }
                        finally
                        {
                            if (dev != null) Marshal.ReleaseComObject(dev);
                        }
                    }
                }
            }
            finally
            {
                if (col != null) Marshal.ReleaseComObject(col);
            }
        }

        public static List<AudioDeviceItem> GetInputDevices()
        {
            List<AudioDeviceItem> list = new List<AudioDeviceItem>();
            IMMDeviceEnumerator enumr = null;
            IMMDevice defDev = null;
            try
            {
                enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                string defId = "";
                if (enumr.GetDefaultAudioEndpoint(eCapture, eConsole, out defDev) == 0 && defDev != null) defDev.GetId(out defId);
                AddDevices(enumr, eCapture, defId, list);
            }
            catch { }
            finally
            {
                if (defDev != null) Marshal.ReleaseComObject(defDev);
                if (enumr != null) Marshal.ReleaseComObject(enumr);
            }
            return list;
        }

        private static string ResolveProcessName(uint pid)
        {
            if (pid == 0) return Strings.Get("SystemSounds");
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return p.ProcessName;
                }
            }
            catch
            {
                return "App (" + pid + ")";
            }
        }

        public static string FindEqApoConfigDir()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\EqualizerAPO", false))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("ConfigPath");
                        if (v != null)
                        {
                            string s = v.ToString();
                            if (!string.IsNullOrEmpty(s) && Directory.Exists(s)) return s;
                        }
                    }
                }
            }
            catch { }

            string fallback = @"C:\Program Files\EqualizerAPO\config";
            return Directory.Exists(fallback) ? fallback : null;
        }

        public static AudioSnapshot GetSnapshot()
        {
            AudioSnapshot snap = new AudioSnapshot
            {
                MasterVolume = 50,
                MasterMuted = false,
                Devices = new List<AudioDeviceItem>(),
                Sessions = new List<AudioSessionItem>()
            };

            string apoDir = FindEqApoConfigDir();
            snap.EqualizerAvailable = apoDir != null;
            snap.EqualizerBackend = apoDir != null ? "Equalizer APO" : "WASAPI";

            IMMDeviceEnumerator enumr = null;
            IMMDevice defDev = null;
            try
            {
                enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                string defId = "";
                if (enumr.GetDefaultAudioEndpoint(eRender, eConsole, out defDev) == 0 && defDev != null)
                {
                    defDev.GetId(out defId);

                    object volObj;
                    if (defDev.Activate(ref IID_IAudioEndpointVolume, CLSCTX_ALL, IntPtr.Zero, out volObj) == 0 && volObj != null)
                    {
                        IAudioEndpointVolume vol = (IAudioEndpointVolume)volObj;
                        try
                        {
                            float scalar;
                            if (vol.GetMasterVolumeLevelScalar(out scalar) == 0)
                                snap.MasterVolume = Math.Max(0, Math.Min(100, (int)Math.Round(scalar * 100f)));
                            bool muted;
                            if (vol.GetMute(out muted) == 0)
                                snap.MasterMuted = muted;
                        }
                        finally { Marshal.ReleaseComObject(vol); }
                    }

                    object meterObj;
                    if (defDev.Activate(ref IID_IAudioMeterInformation, CLSCTX_ALL, IntPtr.Zero, out meterObj) == 0 && meterObj != null)
                    {
                        IAudioMeterInformation meter = (IAudioMeterInformation)meterObj;
                        try
                        {
                            float peak;
                            if (meter.GetPeakValue(out peak) == 0)
                                snap.MasterPeak = Math.Max(0f, Math.Min(1f, peak));
                        }
                        finally { Marshal.ReleaseComObject(meter); }
                    }

                    object mgrObj;
                    if (defDev.Activate(ref IID_IAudioSessionManager2, CLSCTX_ALL, IntPtr.Zero, out mgrObj) == 0 && mgrObj != null)
                    {
                        IAudioSessionManager2 mgr = (IAudioSessionManager2)mgrObj;
                        IAudioSessionEnumerator sEnum = null;
                        try
                        {
                            if (mgr.GetSessionEnumerator(out sEnum) == 0 && sEnum != null)
                            {
                                int count;
                                sEnum.GetCount(out count);
                                HashSet<string> seen = new HashSet<string>();
                                for (int i = 0; i < count; i++)
                                {
                                    IAudioSessionControl ctrl = null;
                                    try
                                    {
                                        if (sEnum.GetSession(i, out ctrl) == 0 && ctrl != null)
                                        {
                                            IAudioSessionControl2 c2 = ctrl as IAudioSessionControl2;
                                            uint pid = 0;
                                            string sid = "";
                                            if (c2 != null)
                                            {
                                                c2.GetProcessId(out pid);
                                                c2.GetSessionIdentifier(out sid);
                                            }
                                            if (string.IsNullOrEmpty(sid)) sid = "pid:" + pid;
                                            string key = pid + ":" + sid;
                                            if (!seen.Add(key)) continue;

                                            string dispName = "";
                                            ctrl.GetDisplayName(out dispName);
                                            if (string.IsNullOrEmpty(dispName) || dispName.StartsWith("@"))
                                            {
                                                dispName = ResolveProcessName(pid);
                                            }

                                            ISimpleAudioVolume simple = ctrl as ISimpleAudioVolume;
                                            if (simple != null)
                                            {
                                                float sv = 1f;
                                                bool sm = false;
                                                simple.GetMasterVolume(out sv);
                                                simple.GetMute(out sm);
                                                float speak = 0f;
                                                IAudioMeterInformation smeter = ctrl as IAudioMeterInformation;
                                                if (smeter != null)
                                                {
                                                    float p;
                                                    if (smeter.GetPeakValue(out p) == 0)
                                                        speak = Math.Max(0f, Math.Min(1f, p));
                                                }
                                                snap.Sessions.Add(new AudioSessionItem
                                                {
                                                    Id = sid,
                                                    Name = dispName,
                                                    ProcessId = pid,
                                                    Volume = Math.Max(0, Math.Min(100, (int)Math.Round(sv * 100f))),
                                                    Muted = sm,
                                                    Peak = speak
                                                });
                                            }
                                        }
                                    }
                                    catch { }
                                    finally
                                    {
                                        if (ctrl != null) Marshal.ReleaseComObject(ctrl);
                                    }
                                }
                            }
                        }
                        finally
                        {
                            if (sEnum != null) Marshal.ReleaseComObject(sEnum);
                            Marshal.ReleaseComObject(mgr);
                        }
                    }
                }

                AddDevices(enumr, eRender, defId, snap.Devices);
            }
            catch { }
            finally
            {
                if (defDev != null) Marshal.ReleaseComObject(defDev);
                if (enumr != null) Marshal.ReleaseComObject(enumr);
            }

            return snap;
        }

        public static bool GetMasterVolumeState(out int volume, out bool muted)
        {
            return GetEndpointVolume(false, out volume, out muted);
        }

        // input: false = default output device, true = default microphone. Returns false when there is no such device.
        public static bool GetEndpointVolume(bool input, out int volume, out bool muted)
        {
            volume = 100;
            muted = false;
            IMMDeviceEnumerator enumr = null;
            IMMDevice defDev = null;
            try
            {
                enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                if (enumr.GetDefaultAudioEndpoint(input ? eCapture : eRender, eConsole, out defDev) == 0 && defDev != null)
                {
                    object volObj;
                    if (defDev.Activate(ref IID_IAudioEndpointVolume, CLSCTX_ALL, IntPtr.Zero, out volObj) == 0 && volObj != null)
                    {
                        IAudioEndpointVolume vol = (IAudioEndpointVolume)volObj;
                        try
                        {
                            float scalar;
                            if (vol.GetMasterVolumeLevelScalar(out scalar) != 0 || vol.GetMute(out muted) != 0) return false;
                            volume = Math.Max(0, Math.Min(100, (int)Math.Round(scalar * 100.0f)));
                            return true;
                        }
                        finally { Marshal.ReleaseComObject(vol); }
                    }
                }
            }
            catch { }
            finally
            {
                if (defDev != null) Marshal.ReleaseComObject(defDev);
                if (enumr != null) Marshal.ReleaseComObject(enumr);
            }
            return false;
        }

        public static bool SetMasterVolume(int volume, bool muted)
        {
            return SetEndpointVolume(false, volume, muted);
        }

        public static bool SetEndpointVolume(bool input, int volume, bool muted)
        {
            IMMDeviceEnumerator enumr = null;
            IMMDevice defDev = null;
            try
            {
                enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                if (enumr.GetDefaultAudioEndpoint(input ? eCapture : eRender, eConsole, out defDev) == 0 && defDev != null)
                {
                    object volObj;
                    if (defDev.Activate(ref IID_IAudioEndpointVolume, CLSCTX_ALL, IntPtr.Zero, out volObj) == 0 && volObj != null)
                    {
                        IAudioEndpointVolume vol = (IAudioEndpointVolume)volObj;
                        try
                        {
                            float scalar = Math.Max(0f, Math.Min(1f, volume / 100f));
                            int hrVolume = vol.SetMasterVolumeLevelScalar(scalar, IntPtr.Zero);
                            int hrMute = vol.SetMute(muted, IntPtr.Zero);
                            return hrVolume >= 0 && hrMute >= 0; // S_FALSE: already in that state
                        }
                        finally { Marshal.ReleaseComObject(vol); }
                    }
                }
            }
            catch { }
            finally
            {
                if (defDev != null) Marshal.ReleaseComObject(defDev);
                if (enumr != null) Marshal.ReleaseComObject(enumr);
            }
            return false;
        }

        public static bool SetDefaultDevice(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId)) return false;
            IPolicyConfig cfg = null;
            try
            {
                cfg = (IPolicyConfig)new PolicyConfigCom();
                bool ok = true;
                for (int role = 0; role <= 2; role++) ok &= cfg.SetDefaultEndpoint(deviceId, role) >= 0;
                return ok;
            }
            catch { }
            finally
            {
                if (cfg != null) Marshal.ReleaseComObject(cfg);
            }
            return false;
        }

        public static bool SetSessionVolume(string sessionId, int volume, bool muted)
        {
            if (string.IsNullOrEmpty(sessionId)) return false;
            IMMDeviceEnumerator enumr = null;
            IMMDevice defDev = null;
            try
            {
                enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                if (enumr.GetDefaultAudioEndpoint(eRender, eConsole, out defDev) == 0 && defDev != null)
                {
                    object mgrObj;
                    if (defDev.Activate(ref IID_IAudioSessionManager2, CLSCTX_ALL, IntPtr.Zero, out mgrObj) == 0 && mgrObj != null)
                    {
                        IAudioSessionManager2 mgr = (IAudioSessionManager2)mgrObj;
                        IAudioSessionEnumerator sEnum = null;
                        try
                        {
                            if (mgr.GetSessionEnumerator(out sEnum) == 0 && sEnum != null)
                            {
                                int count;
                                sEnum.GetCount(out count);
                                float scalar = Math.Max(0f, Math.Min(1f, volume / 100f));
                                for (int i = 0; i < count; i++)
                                {
                                    IAudioSessionControl ctrl = null;
                                    try
                                    {
                                        if (sEnum.GetSession(i, out ctrl) == 0 && ctrl != null)
                                        {
                                            IAudioSessionControl2 c2 = ctrl as IAudioSessionControl2;
                                            string sid = "";
                                            if (c2 != null) c2.GetSessionIdentifier(out sid);
                                            if (string.Equals(sid, sessionId, StringComparison.OrdinalIgnoreCase))
                                            {
                                                ISimpleAudioVolume simple = ctrl as ISimpleAudioVolume;
                                                if (simple == null) return false;
                                                int hrVolume = simple.SetMasterVolume(scalar, IntPtr.Zero);
                                                int hrMute = simple.SetMute(muted, IntPtr.Zero);
                                                return hrVolume >= 0 && hrMute >= 0;
                                            }
                                        }
                                    }
                                    finally
                                    {
                                        if (ctrl != null) Marshal.ReleaseComObject(ctrl);
                                    }
                                }
                            }
                        }
                        finally
                        {
                            if (sEnum != null) Marshal.ReleaseComObject(sEnum);
                            Marshal.ReleaseComObject(mgr);
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (defDev != null) Marshal.ReleaseComObject(defDev);
                if (enumr != null) Marshal.ReleaseComObject(enumr);
            }
            return false;
        }

        public static bool ApplyEqBands(int[] bands)
        {
            return ApplyEqBands(bands, true);
        }

        public static bool ApplyEqBands(int[] bands, bool enabled)
        {
            string dir = FindEqApoConfigDir();
            if (dir == null) return false;
            try
            {
                if (bands != null)
                {
                    string[] pts = new string[EqFreqs.Length];
                    for (int i = 0; i < EqFreqs.Length; i++)
                    {
                        int db = i < bands.Length ? Math.Max(-12, Math.Min(12, bands[i])) : 0;
                        pts[i] = EqFreqs[i] + " " + db;
                    }
                    string eqFile = Path.Combine(dir, "sesle_eq.txt");
                    File.WriteAllText(eqFile, "# Sesle (Tarus) 10-Band EQ\r\nGraphicEQ: " + string.Join("; ", pts) + "\r\n");
                }

                string mainCfg = Path.Combine(dir, "config.txt");
                string targetLine = enabled ? "Include: sesle_eq.txt" : "# Include: sesle_eq.txt";
                if (File.Exists(mainCfg))
                {
                    string[] lines = File.ReadAllLines(mainCfg);
                    bool found = false;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string trimmed = (lines[i] ?? "").Trim();
                        if (trimmed.EndsWith("sesle_eq.txt", StringComparison.OrdinalIgnoreCase))
                        {
                            lines[i] = targetLine;
                            found = true;
                        }
                    }
                    if (found)
                    {
                        File.WriteAllText(mainCfg, string.Join("\r\n", lines) + "\r\n");
                    }
                    else
                    {
                        string existing = File.ReadAllText(mainCfg).TrimEnd();
                        File.WriteAllText(mainCfg, (existing.Length > 0 ? existing + "\r\n" : "") + targetLine + "\r\n");
                    }
                }
                else
                {
                    File.WriteAllText(mainCfg, targetLine + "\r\n");
                }
                return true;
            }
            catch { return false; }
        }

        public static void GetMeterLevels(out float masterPeak, out Dictionary<string, float> sessionPeaks)
        {
            masterPeak = 0f;
            sessionPeaks = new Dictionary<string, float>();
            IMMDeviceEnumerator enumr = null;
            IMMDevice defDev = null;
            try
            {
                enumr = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                if (enumr.GetDefaultAudioEndpoint(eRender, eConsole, out defDev) == 0 && defDev != null)
                {
                    object meterObj;
                    if (defDev.Activate(ref IID_IAudioMeterInformation, CLSCTX_ALL, IntPtr.Zero, out meterObj) == 0 && meterObj != null)
                    {
                        IAudioMeterInformation meter = (IAudioMeterInformation)meterObj;
                        try
                        {
                            float peak;
                            if (meter.GetPeakValue(out peak) == 0)
                                masterPeak = Math.Max(0f, Math.Min(1f, peak));
                        }
                        finally { Marshal.ReleaseComObject(meter); }
                    }

                    object mgrObj;
                    if (defDev.Activate(ref IID_IAudioSessionManager2, CLSCTX_ALL, IntPtr.Zero, out mgrObj) == 0 && mgrObj != null)
                    {
                        IAudioSessionManager2 mgr = (IAudioSessionManager2)mgrObj;
                        IAudioSessionEnumerator sEnum = null;
                        try
                        {
                            if (mgr.GetSessionEnumerator(out sEnum) == 0 && sEnum != null)
                            {
                                int count;
                                sEnum.GetCount(out count);
                                for (int i = 0; i < count; i++)
                                {
                                    IAudioSessionControl ctrl = null;
                                    try
                                    {
                                        if (sEnum.GetSession(i, out ctrl) == 0 && ctrl != null)
                                        {
                                            IAudioSessionControl2 c2 = ctrl as IAudioSessionControl2;
                                            uint pid = 0;
                                            string sid = "";
                                            if (c2 != null)
                                            {
                                                c2.GetProcessId(out pid);
                                                c2.GetSessionIdentifier(out sid);
                                            }
                                            if (string.IsNullOrEmpty(sid)) sid = "pid:" + pid;

                                            IAudioMeterInformation smeter = ctrl as IAudioMeterInformation;
                                            if (smeter != null)
                                            {
                                                float p;
                                                if (smeter.GetPeakValue(out p) == 0)
                                                {
                                                    float clamped = Math.Max(0f, Math.Min(1f, p));
                                                    float prev;
                                                    if (!sessionPeaks.TryGetValue(sid, out prev) || clamped > prev)
                                                    {
                                                        sessionPeaks[sid] = clamped;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    catch { }
                                    finally
                                    {
                                        if (ctrl != null) Marshal.ReleaseComObject(ctrl);
                                    }
                                }
                            }
                        }
                        finally
                        {
                            if (sEnum != null) Marshal.ReleaseComObject(sEnum);
                            Marshal.ReleaseComObject(mgr);
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (defDev != null) Marshal.ReleaseComObject(defDev);
                if (enumr != null) Marshal.ReleaseComObject(enumr);
            }
        }
    }
}
