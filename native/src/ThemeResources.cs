using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Sesle
{
    internal static class ThemeResources
    {
        public static ResourceDictionary CreateResourceDictionary(TarusPalette p)
        {
            if (p == null) p = TarusPalette.Create("dark", "#2F6FEB");

            string accent = TarusPalette.ToHex(p.Accent);
            string accentHover = TarusPalette.ToHex(p.AccentHover);
            string accentBorder = TarusPalette.ToHex(p.AccentBorder);
            string accentGlowHover = TarusPalette.ToHexAlpha(p.Accent, 0x38);
            string accentGlowDrag = TarusPalette.ToHexAlpha(p.Accent, 0x55);

            string ctrlBg = TarusPalette.ToHex(p.ControlBg);
            string ctrlHover = TarusPalette.ToHex(p.ControlHoverBg);
            string ctrlBorder = TarusPalette.ToHex(p.ControlBorder);
            string inputBg = TarusPalette.ToHex(p.InputBg);
            string cardBg = TarusPalette.ToHex(p.CardBg);
            string cardBorder = TarusPalette.ToHex(p.CardBorder);
            string navHover = TarusPalette.ToHex(p.NavHoverBg);
            string navSelected = TarusPalette.ToHex(p.NavSelectedBg);
            string textWhite = TarusPalette.ToHex(p.TextWhite);
            string textPrimary = TarusPalette.ToHex(p.TextPrimary);
            string textSecondary = TarusPalette.ToHex(p.TextSecondary);
            string textMuted = TarusPalette.ToHex(p.TextMuted);
            string trackUnfilled = TarusPalette.ToHex(p.TrackUnfilled);
            string thumbFill = TarusPalette.ToHex(p.ThumbFill);
            string thumbStroke = TarusPalette.ToHex(p.ThumbStroke);
            string disabledBg = TarusPalette.ToHex(p.HeaderBg);
            string disabledText = TarusPalette.ToHex(p.TextSubtle);
            string scrollThumb = p.IsLight ? "#5594A3B8" : "#3894A3B8";

            string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

    <!-- Circular Slider Thumb -->
    <Style x:Key='ModernSliderThumb' TargetType='Thumb'>
        <Setter Property='Width' Value='17'/>
        <Setter Property='Height' Value='17'/>
        <Setter Property='SnapsToDevicePixels' Value='True'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Thumb'>
                    <Grid>
                        <Ellipse x:Name='Halo' Width='21' Height='21' Margin='-2' Fill='Transparent'/>
                        <Ellipse x:Name='Circle' Width='17' Height='17' Fill='{THUMB_FILL}' Stroke='{THUMB_STROKE}' StrokeThickness='1'>
                            <Ellipse.Effect>
                                <DropShadowEffect BlurRadius='4' ShadowDepth='1' Opacity='0.35' Color='#000000'/>
                            </Ellipse.Effect>
                        </Ellipse>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Halo' Property='Fill' Value='{ACCENT_GLOW_HOVER}'/>
                        </Trigger>
                        <Trigger Property='IsDragging' Value='True'>
                            <Setter TargetName='Halo' Property='Fill' Value='{ACCENT_GLOW_DRAG}'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='Circle' Property='Opacity' Value='0.45'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Tarus Brand Accent Track Slider -->
    <Style x:Key='BlueSliderStyle' TargetType='Slider'>
        <Setter Property='Height' Value='24'/>
        <Setter Property='IsMoveToPointEnabled' Value='True'/>
        <Setter Property='SnapsToDevicePixels' Value='True'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Slider'>
                    <Grid VerticalAlignment='Center' Background='Transparent'>
                        <Border Height='6' CornerRadius='3' Background='{TRACK_UNFILLED}' VerticalAlignment='Center'/>
                        <Track x:Name='PART_Track' VerticalAlignment='Center'>
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Command='Slider.DecreaseLarge' Focusable='False' Cursor='Hand'>
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType='RepeatButton'>
                                            <Border Height='6' CornerRadius='3,0,0,3' VerticalAlignment='Center' Background='{ACCENT}'/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.DecreaseRepeatButton>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Command='Slider.IncreaseLarge' Focusable='False' Cursor='Hand'>
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType='RepeatButton'>
                                            <Border Height='18' Background='Transparent'/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.IncreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb Style='{StaticResource ModernSliderThumb}'/>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter Property='Opacity' Value='0.42'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Windows 11 / Twinkle Tray Vertical Pill Slider Thumb -->
    <Style x:Key='WinSliderThumb' TargetType='Thumb'>
        <Setter Property='Width' Value='8'/>
        <Setter Property='Height' Value='22'/>
        <Setter Property='SnapsToDevicePixels' Value='True'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Thumb'>
                    <Border x:Name='Pill' Width='8' Height='22' CornerRadius='4' Background='{ACCENT}'/>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Pill' Property='Background' Value='{ACCENT_HOVER}'/>
                        </Trigger>
                        <Trigger Property='IsDragging' Value='True'>
                            <Setter TargetName='Pill' Property='Opacity' Value='0.85'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='Pill' Property='Opacity' Value='0.45'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Windows 11 / Twinkle Tray Thin Track Slider -->
    <Style x:Key='WinSliderStyle' TargetType='Slider'>
        <Setter Property='Height' Value='24'/>
        <Setter Property='IsMoveToPointEnabled' Value='True'/>
        <Setter Property='SnapsToDevicePixels' Value='True'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Slider'>
                    <Grid VerticalAlignment='Center' Background='Transparent'>
                        <Border Height='2' CornerRadius='1' Background='{TRACK_UNFILLED}' VerticalAlignment='Center'/>
                        <Track x:Name='PART_Track' VerticalAlignment='Center'>
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Command='Slider.DecreaseLarge' Focusable='False' Cursor='Hand'>
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType='RepeatButton'>
                                            <Border Height='2' CornerRadius='1,0,0,1' VerticalAlignment='Center' Background='{ACCENT}'/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.DecreaseRepeatButton>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Command='Slider.IncreaseLarge' Focusable='False' Cursor='Hand'>
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType='RepeatButton'>
                                            <Border Height='18' Background='Transparent'/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.IncreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb Style='{StaticResource WinSliderThumb}'/>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter Property='Opacity' Value='0.42'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Warm-to-Cool Gradient Slider (Color Temperature) -->
    <Style x:Key='TempSliderStyle' TargetType='Slider'>
        <Setter Property='Height' Value='24'/>
        <Setter Property='IsMoveToPointEnabled' Value='True'/>
        <Setter Property='SnapsToDevicePixels' Value='True'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Slider'>
                    <Grid VerticalAlignment='Center' Background='Transparent'>
                        <Border Height='6' CornerRadius='3' VerticalAlignment='Center'>
                            <Border.Background>
                                <LinearGradientBrush StartPoint='0,0' EndPoint='1,0'>
                                    <GradientStop Color='#D9853B' Offset='0.0'/>
                                    <GradientStop Color='#AA794C' Offset='0.25'/>
                                    <GradientStop Color='#737C8C' Offset='0.50'/>
                                    <GradientStop Color='#4F84C4' Offset='0.78'/>
                                    <GradientStop Color='#3B82F6' Offset='1.0'/>
                                </LinearGradientBrush>
                            </Border.Background>
                        </Border>
                        <Track x:Name='PART_Track' VerticalAlignment='Center'>
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Command='Slider.DecreaseLarge' Focusable='False' Cursor='Hand'>
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType='RepeatButton'>
                                            <Border Height='18' Background='Transparent'/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.DecreaseRepeatButton>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Command='Slider.IncreaseLarge' Focusable='False' Cursor='Hand'>
                                    <RepeatButton.Template>
                                        <ControlTemplate TargetType='RepeatButton'>
                                            <Border Height='18' Background='Transparent'/>
                                        </ControlTemplate>
                                    </RepeatButton.Template>
                                </RepeatButton>
                            </Track.IncreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb Style='{StaticResource ModernSliderThumb}'/>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter Property='Opacity' Value='0.42'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Tarus Primary Brand Button (#2f6feb / #255ec4) -->
    <Style x:Key='PrimaryBlueButton' TargetType='Button'>
        <Setter Property='Height' Value='34'/>
        <Setter Property='Padding' Value='14,0'/>
        <Setter Property='Foreground' Value='#FFFFFF'/>
        <Setter Property='Background' Value='{ACCENT}'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='FontWeight' Value='Medium'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='Bg' Background='{TemplateBinding Background}' BorderBrush='{ACCENT_BORDER}' BorderThickness='1' CornerRadius='6' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bg' Property='Background' Value='{ACCENT_HOVER}'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='Bg' Property='Background' Value='{DISABLED_BG}'/>
                            <Setter TargetName='Bg' Property='BorderBrush' Value='{CARD_BORDER}'/>
                            <Setter Property='Foreground' Value='{DISABLED_TEXT}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Tarus Neutral Action Button (n2d323b / hover n383e4a) -->
    <Style x:Key='DarkActionButton' TargetType='Button'>
        <Setter Property='Height' Value='35'/>
        <Setter Property='Padding' Value='12,0'/>
        <Setter Property='Foreground' Value='{TEXT_PRIMARY}'/>
        <Setter Property='Background' Value='{CTRL_BG}'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='Bg' Background='{TemplateBinding Background}' CornerRadius='6' BorderBrush='{CTRL_BORDER}' BorderThickness='1' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bg' Property='Background' Value='{CTRL_HOVER}'/>
                            <Setter Property='Foreground' Value='{TEXT_WHITE}'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='Bg' Property='Background' Value='{DISABLED_BG}'/>
                            <Setter TargetName='Bg' Property='BorderBrush' Value='{CARD_BORDER}'/>
                            <Setter Property='Foreground' Value='{DISABLED_TEXT}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Tarus Secondary Highlight Button -->
    <Style x:Key='SecondaryActionButton' TargetType='Button'>
        <Setter Property='Height' Value='35'/>
        <Setter Property='Padding' Value='12,0'/>
        <Setter Property='Foreground' Value='{TEXT_WHITE}'/>
        <Setter Property='Background' Value='{CTRL_HOVER}'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='Bg' Background='{TemplateBinding Background}' CornerRadius='6' BorderBrush='{CTRL_BORDER}' BorderThickness='1' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bg' Property='BorderBrush' Value='{ACCENT}'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter TargetName='Bg' Property='Opacity' Value='0.45'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Header Icon Buttons (Tarus row-action opacity 0.65 -> 1.0) -->
    <Style x:Key='HeaderIconButton' TargetType='Button'>
        <Setter Property='Width' Value='26'/>
        <Setter Property='Height' Value='26'/>
        <Setter Property='Foreground' Value='{TEXT_MUTED}'/>
        <Setter Property='Background' Value='Transparent'/>
        <Setter Property='FontSize' Value='13'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='Bg' Background='{TemplateBinding Background}' CornerRadius='5'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bg' Property='Background' Value='{CTRL_HOVER}'/>
                            <Setter Property='Foreground' Value='{TEXT_WHITE}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Pill Choice / Chip Button -->
    <Style x:Key='PillChoiceButton' TargetType='Button'>
        <Setter Property='Height' Value='27'/>
        <Setter Property='Padding' Value='10,0'/>
        <Setter Property='Foreground' Value='{TEXT_PRIMARY}'/>
        <Setter Property='Background' Value='{CTRL_BG}'/>
        <Setter Property='FontSize' Value='12'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='Button'>
                    <Border x:Name='Bg' Background='{TemplateBinding Background}' CornerRadius='6' BorderBrush='{CTRL_BORDER}' BorderThickness='1' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Bg' Property='Background' Value='{CTRL_HOVER}'/>
                            <Setter TargetName='Bg' Property='BorderBrush' Value='{ACCENT}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Toggle Switch -->
    <Style x:Key='Win11ToggleSwitch' TargetType='CheckBox'>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='VerticalAlignment' Value='Center'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='CheckBox'>
                    <Border x:Name='Track' Width='38' Height='20' CornerRadius='10' Background='{CTRL_BG}' BorderBrush='{CTRL_BORDER}' BorderThickness='1'>
                        <Ellipse x:Name='Knob' Width='13' Height='13' Fill='{TEXT_SECONDARY}' HorizontalAlignment='Left' Margin='2.5,0,0,0'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='Track' Property='Background' Value='{ACCENT}'/>
                            <Setter TargetName='Track' Property='BorderBrush' Value='{ACCENT}'/>
                            <Setter TargetName='Knob' Property='HorizontalAlignment' Value='Right'/>
                            <Setter TargetName='Knob' Property='Margin' Value='0,0,2.5,0'/>
                            <Setter TargetName='Knob' Property='Fill' Value='#FFFFFF'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter Property='Opacity' Value='0.42'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Modern CheckBox -->
    <Style x:Key='ModernCheckBox' TargetType='CheckBox'>
        <Setter Property='Foreground' Value='{TEXT_PRIMARY}'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='VerticalContentAlignment' Value='Center'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='CheckBox'>
                    <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                        <Border x:Name='Box' Width='16' Height='16' CornerRadius='4' Background='{INPUT_BG}' BorderBrush='{CTRL_BORDER}' BorderThickness='1' VerticalAlignment='Center'>
                            <Path x:Name='CheckMark' Data='M 3 8 L 6.2 11.2 L 12.2 4.2' Stroke='#FFFFFF' StrokeThickness='1.8' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/>
                        </Border>
                        <ContentPresenter Margin='8,0,0,0' VerticalAlignment='Center'/>
                    </StackPanel>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='Box' Property='Background' Value='{ACCENT}'/>
                            <Setter TargetName='Box' Property='BorderBrush' Value='{ACCENT}'/>
                            <Setter TargetName='CheckMark' Property='Visibility' Value='Visible'/>
                        </Trigger>
                        <Trigger Property='IsMouseOver' Value='True'>
                            <Setter TargetName='Box' Property='BorderBrush' Value='{ACCENT}'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter Property='Opacity' Value='0.45'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Modern RadioButton -->
    <Style x:Key='ModernRadioButton' TargetType='RadioButton'>
        <Setter Property='Foreground' Value='{TEXT_PRIMARY}'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='RadioButton'>
                    <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                        <Grid Width='16' Height='16' VerticalAlignment='Center'>
                            <Ellipse x:Name='Outer' Fill='{INPUT_BG}' Stroke='{CTRL_BORDER}' StrokeThickness='1.2'/>
                            <Ellipse x:Name='Inner' Width='6' Height='6' Fill='#FFFFFF' Visibility='Collapsed'/>
                        </Grid>
                        <ContentPresenter Margin='8,0,0,0' VerticalAlignment='Center'/>
                    </StackPanel>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsChecked' Value='True'>
                            <Setter TargetName='Outer' Property='Fill' Value='{ACCENT}'/>
                            <Setter TargetName='Outer' Property='Stroke' Value='{ACCENT}'/>
                            <Setter TargetName='Inner' Property='Visibility' Value='Visible'/>
                        </Trigger>
                        <Trigger Property='IsEnabled' Value='False'>
                            <Setter Property='Opacity' Value='0.45'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Tarus Input TextBox -->
    <Style x:Key='DarkTextBox' TargetType='TextBox'>
        <Setter Property='Background' Value='{INPUT_BG}'/>
        <Setter Property='Foreground' Value='{TEXT_WHITE}'/>
        <Setter Property='CaretBrush' Value='{TEXT_WHITE}'/>
        <Setter Property='BorderBrush' Value='{CARD_BORDER}'/>
        <Setter Property='BorderThickness' Value='1'/>
        <Setter Property='Padding' Value='10,6'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='VerticalContentAlignment' Value='Center'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='TextBox'>
                    <Border x:Name='Border' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='6'>
                        <ScrollViewer x:Name='PART_ContentHost' Margin='2,0' VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsFocused' Value='True'>
                            <Setter TargetName='Border' Property='BorderBrush' Value='{ACCENT}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Tarus 6px Slim ScrollBar -->
    <Style TargetType='ScrollBar'>
        <Setter Property='Background' Value='Transparent'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='ScrollBar'>
                    <Track x:Name='PART_Track' IsDirectionReversed='True'>
                        <Track.Thumb>
                            <Thumb>
                                <Thumb.Template>
                                    <ControlTemplate TargetType='Thumb'>
                                        <Border Background='{SCROLL_THUMB}' CornerRadius='3' Margin='1,2'/>
                                    </ControlTemplate>
                                </Thumb.Template>
                            </Thumb>
                        </Track.Thumb>
                    </Track>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
        <Style.Triggers>
            <Trigger Property='Orientation' Value='Vertical'>
                <Setter Property='Width' Value='6'/>
            </Trigger>
            <Trigger Property='Orientation' Value='Horizontal'>
                <Setter Property='Height' Value='6'/>
            </Trigger>
        </Style.Triggers>
    </Style>

    <!-- Tarus Custom Combobox -->
    <Style x:Key='DarkComboBoxItem' TargetType='ComboBoxItem'>
        <Setter Property='Foreground' Value='{TEXT_PRIMARY}'/>
        <Setter Property='Background' Value='Transparent'/>
        <Setter Property='Padding' Value='10,7'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='ComboBoxItem'>
                    <Border x:Name='ItemBg' Background='{TemplateBinding Background}' CornerRadius='5' Margin='4,2' Padding='{TemplateBinding Padding}'>
                        <ContentPresenter VerticalAlignment='Center'/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property='IsHighlighted' Value='True'>
                            <Setter TargetName='ItemBg' Property='Background' Value='{NAV_HOVER}'/>
                            <Setter Property='Foreground' Value='{TEXT_WHITE}'/>
                        </Trigger>
                        <Trigger Property='IsSelected' Value='True'>
                            <Setter TargetName='ItemBg' Property='Background' Value='{NAV_SELECTED}'/>
                            <Setter Property='Foreground' Value='{TEXT_WHITE}'/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key='DarkComboBox' TargetType='ComboBox'>
        <Setter Property='Height' Value='34'/>
        <Setter Property='Foreground' Value='{TEXT_WHITE}'/>
        <Setter Property='Background' Value='{INPUT_BG}'/>
        <Setter Property='BorderBrush' Value='{CARD_BORDER}'/>
        <Setter Property='FontSize' Value='12.5'/>
        <Setter Property='Cursor' Value='Hand'/>
        <Setter Property='ItemContainerStyle' Value='{StaticResource DarkComboBoxItem}'/>
        <Setter Property='Template'>
            <Setter.Value>
                <ControlTemplate TargetType='ComboBox'>
                    <Grid>
                        <ToggleButton x:Name='ToggleButton'
                                      Focusable='False'
                                      IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                                      ClickMode='Press'>
                            <ToggleButton.Template>
                                <ControlTemplate TargetType='ToggleButton'>
                                    <Border x:Name='Border' Background='{INPUT_BG}' BorderBrush='{CARD_BORDER}' BorderThickness='1' CornerRadius='6'>
                                        <Grid>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='28'/>
                                            </Grid.ColumnDefinitions>
                                            <Path Grid.Column='1' Data='M 0 0 L 4.5 4.5 L 9 0 Z' Fill='{TEXT_MUTED}' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                        </Grid>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsMouseOver' Value='True'>
                                            <Setter TargetName='Border' Property='BorderBrush' Value='{CTRL_BORDER}'/>
                                        </Trigger>
                                        <Trigger Property='IsChecked' Value='True'>
                                            <Setter TargetName='Border' Property='BorderBrush' Value='{ACCENT}'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </ToggleButton.Template>
                        </ToggleButton>

                        <ContentPresenter x:Name='ContentSite'
                                          IsHitTestVisible='False'
                                          Content='{TemplateBinding SelectionBoxItem}'
                                          ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                                          Margin='11,0,30,0'
                                          VerticalAlignment='Center'
                                          HorizontalAlignment='Left'/>

                        <Popup x:Name='Popup'
                               Placement='Bottom'
                               VerticalOffset='4'
                               IsOpen='{TemplateBinding IsDropDownOpen}'
                               AllowsTransparency='True'
                               Focusable='False'
                               SnapsToDevicePixels='True'
                               PopupAnimation='Fade'>
                            <Grid Margin='6'>
                                <Border Background='{CARD_BG}' CornerRadius='8'>
                                    <Border.Effect>
                                        <DropShadowEffect BlurRadius='12' ShadowDepth='3' Opacity='0.35' Color='#000000'/>
                                    </Border.Effect>
                                </Border>
                                <Border MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}'
                                        MaxHeight='340'
                                        Background='{CARD_BG}'
                                        BorderBrush='{CTRL_BORDER}'
                                        BorderThickness='1'
                                        CornerRadius='8'
                                        Padding='0,4'>
                                    <ScrollViewer VerticalScrollBarVisibility='Auto'
                                                  HorizontalScrollBarVisibility='Disabled'
                                                  CanContentScroll='True'
                                                  SnapsToDevicePixels='True'>
                                        <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/>
                                    </ScrollViewer>
                                </Border>
                            </Grid>
                        </Popup>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

</ResourceDictionary>";

            xaml = xaml
                .Replace("{ACCENT}", accent)
                .Replace("{ACCENT_HOVER}", accentHover)
                .Replace("{ACCENT_BORDER}", accentBorder)
                .Replace("{ACCENT_GLOW_HOVER}", accentGlowHover)
                .Replace("{ACCENT_GLOW_DRAG}", accentGlowDrag)
                .Replace("{CTRL_BG}", ctrlBg)
                .Replace("{CTRL_HOVER}", ctrlHover)
                .Replace("{CTRL_BORDER}", ctrlBorder)
                .Replace("{INPUT_BG}", inputBg)
                .Replace("{CARD_BG}", cardBg)
                .Replace("{CARD_BORDER}", cardBorder)
                .Replace("{NAV_HOVER}", navHover)
                .Replace("{NAV_SELECTED}", navSelected)
                .Replace("{TEXT_WHITE}", textWhite)
                .Replace("{TEXT_PRIMARY}", textPrimary)
                .Replace("{TEXT_SECONDARY}", textSecondary)
                .Replace("{TEXT_MUTED}", textMuted)
                .Replace("{TRACK_UNFILLED}", trackUnfilled)
                .Replace("{THUMB_FILL}", thumbFill)
                .Replace("{THUMB_STROKE}", thumbStroke)
                .Replace("{DISABLED_BG}", disabledBg)
                .Replace("{DISABLED_TEXT}", disabledText)
                .Replace("{SCROLL_THUMB}", scrollThumb);

            return (ResourceDictionary)XamlReader.Parse(xaml);
        }

        /// <summary>
        /// Tarus motion standard (hareket.css A1b): 240ms cubic-ease fade + gentle 14px upward slide.
        /// </summary>
        public static void AnimateTarusEntry(UIElement target)
        {
            if (target == null) return;
            TranslateTransform tt = new TranslateTransform(0, 14);
            target.RenderTransform = tt;
            target.Opacity = 0;

            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease };
            DoubleAnimation slide = new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease };
            slide.Completed += delegate
            {
                target.RenderTransform = null;
            };

            target.BeginAnimation(UIElement.OpacityProperty, fade);
            tt.BeginAnimation(TranslateTransform.YProperty, slide);
        }
    }
}

