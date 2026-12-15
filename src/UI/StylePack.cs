using Noesis;

namespace UI;

/// <summary>Apply to a newly constructed page before attaching it. No global theme mutations.</summary>
public sealed partial class StylePack
{
    public static StylePack Vanilla { get; } = new("Vanilla",
        0x1E2022, 0x2A2C2F, 0x393D40, 0x232527, 0x424548, 0xD0D2D6, 0x989FA7, 0xD5A876, 0x393D40, 0xBF4938, 12);

    public string Name { get; }
    public int Canvas { get; }
    public int PanelColor { get; }
    public int Card { get; }
    public int Field { get; }
    public int Line { get; }
    public int Text { get; }
    public int Muted { get; }
    public int Accent { get; }
    public int Selected { get; }
    public int Check { get; }
    public float Size { get; }

    public StylePack(string name, int canvas, int panel, int card, int field, int line, int text,
        int muted, int accent, int selected, int check, float size)
    {
        Name = name;
        Canvas = canvas;
        PanelColor = panel;
        Card = card;
        Field = field;
        Line = line;
        Text = text;
        Muted = muted;
        Accent = accent;
        Selected = selected;
        Check = check;
        Size = size;
    }

    public static Brush Paint(int rgb) => new SolidColorBrush(Color.FromRgb(
        (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));

    private ControlTemplate? tabFace, subTabFace;
    internal ControlTemplate TabFace => tabFace ??= this == Vanilla
        ? NativeUi.FromXaml<ControlTemplate>("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
              <Border Background="{TemplateBinding Background}" BorderThickness="1,1,1,0"
                      BorderBrush="#3F4147" CornerRadius="3,3,0,0">
                <Grid>
                  <Border BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}"/>
                  <TextBlock x:Name="Title" Text="{TemplateBinding Content}" Margin="{TemplateBinding Padding}"
                             Foreground="{TemplateBinding Foreground}" FontSize="{TemplateBinding FontSize}"
                             VerticalAlignment="Center" HorizontalAlignment="Center"/>
                </Grid>
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property="IsMouseOver" Value="True">
                  <Setter TargetName="Title" Property="Foreground" Value="#D7D7D7"/>
                </Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
            """)
        : MakeTabFace("3,3,0,0");
    internal ControlTemplate SubTabFace => subTabFace ??= MakeTabFace("3");
    internal static ControlTemplate IconTab(string geometry)
    {
        var data = System.Security.SecurityElement.Escape(geometry);
        return MakeTabFace("3", $$"""
            <Path Data="{{data}}" Width="14" Height="14" Stretch="Uniform" StrokeThickness="1.5"
                  Stroke="{TemplateBinding Foreground}" Margin="0,0,6,0"/>
            """);
    }

    private static ControlTemplate MakeTabFace(string corners, string icon = "") => NativeUi.FromXaml<ControlTemplate>($$"""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Border x:Name="Frame" Background="{TemplateBinding Background}" CornerRadius="{{corners}}"
                  BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}"
                  Padding="{TemplateBinding Padding}">
            <StackPanel Orientation="Horizontal">
              {{icon}}
              <TextBlock Text="{TemplateBinding Content}" FontSize="{TemplateBinding FontSize}"
                         Foreground="{TemplateBinding Foreground}" VerticalAlignment="Center"/>
            </StackPanel>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="Frame" Property="BorderBrush" Value="#E6E8EB"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);

    private ControlTemplate? hubCheck;
    internal ControlTemplate HubCheck => hubCheck ??= NativeUi.FromXaml<ControlTemplate>($$"""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="CheckBox">
          <StackPanel Orientation="Horizontal">
            <Border x:Name="Box" Width="20" Height="20" CornerRadius="2" Background="#393D40"
                    BorderThickness="1" BorderBrush="Transparent" Margin="0,0,6,0">
              <Path x:Name="Tick" Data="M1,6 L6,10 L14,1" Stroke="#{{Canvas:X6}}" StrokeThickness="2.6"
                    HorizontalAlignment="Center" VerticalAlignment="Center" Opacity="0"/>
            </Border>
            <ContentPresenter Content="{TemplateBinding Content}" VerticalAlignment="Center"/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property="IsChecked" Value="True">
              <Setter TargetName="Box" Property="Background" Value="#{{Check:X6}}"/>
              <Setter TargetName="Tick" Property="Opacity" Value="1"/>
            </Trigger>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="Box" Property="BorderBrush" Value="#{{Text:X6}}"/>
            </Trigger>
            <Trigger Property="IsEnabled" Value="False">
              <Setter TargetName="Box" Property="Opacity" Value="0.5"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);

    private ControlTemplate? checkFace;
    private ControlTemplate CheckFace => checkFace ??= NativeUi.FromXaml<ControlTemplate>($$"""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="CheckBox">
          <StackPanel Orientation="Horizontal">
            <Border x:Name="Box" Width="21" Height="21" CornerRadius="2" Background="#{{Field:X6}}"
                    BorderThickness="1" BorderBrush="#{{Line:X6}}" Margin="0,0,6,0">
              <TextBlock x:Name="Mark" Text="" FontWeight="Bold" HorizontalAlignment="Center"
                         VerticalAlignment="Center" Foreground="#{{Canvas:X6}}" FontSize="16"/>
            </Border>
            <ContentPresenter Content="{TemplateBinding Content}" VerticalAlignment="Center"/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property="IsChecked" Value="True">
              <Setter TargetName="Box" Property="Background" Value="#{{Check:X6}}"/>
              <Setter TargetName="Mark" Property="Text" Value="✓"/>
            </Trigger>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="Box" Property="BorderBrush" Value="#{{Text:X6}}"/>
            </Trigger>
            <Trigger Property="IsEnabled" Value="False">
              <Setter TargetName="Box" Property="Opacity" Value="0.5"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);

    public T Apply<T>(T root) where T : FrameworkElement
    {
        if (this != Vanilla) Visit(root);
        return root;
    }

    // Walk user content, leaving generated templates and data-bound items alone.
    private void Visit(FrameworkElement element)
    {
        if (element is TextBlock label)
        {
            if (label.Foreground == NativeUi.TextBrush) label.Foreground = Paint(Text);
            if (label.FontSize == 12) label.FontSize = Size;
        }
        if (element is Control control)
        {
            if (control is CheckBox box && !box.IsThreeState) box.Template = CheckFace;
            control.FontSize = Size;
            control.BorderBrush = Paint(Line);
            control.Foreground = Paint(control is ProgressBar ? Selected : Text);
            control.Background = Paint(control switch
            {
                TextBox or ComboBox or ListBox or TreeView => Field,
                CheckBox or RadioButton => PanelColor,
                ButtonBase or TabItem => Card,
                _ => PanelColor
            });
        }
        if (element.ContextMenu is ContextMenu menu) Visit(menu);
        switch (element)
        {
            case Panel panel:
                for (int i = 0; i < panel.Children.Count; i++)
                    if (panel.Children[i] is FrameworkElement child) Visit(child);
                break;
            case Border border:
                if (border.Child is FrameworkElement inside)
                {
                    border.BorderBrush = Paint(Line);
                    border.Background = Paint(Card);
                    Visit(inside);
                }
                break;
            case ContentControl content when content.Content is FrameworkElement body:
                Visit(body);
                break;
            case ItemsControl items when items.ItemsSource == null:
                for (int i = 0; i < items.Items.Count; i++)
                    if (items.Items[i] is FrameworkElement item) Visit(item);
                break;
        }
    }
}
