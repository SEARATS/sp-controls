using Noesis;

namespace UI;

/// <summary>Apply to a newly constructed page before attaching it. No global theme mutations.</summary>
public sealed class StylePack
{
    public static StylePack Vanilla { get; } = new("Vanilla",
        0x1C1E20, 0x242629, 0x303338, 0x17191B, 0x505359, 0xD0D2D6, 0xA6A9AE, 0xD5A876, 0x634B34, 0xD5A876, 12);
    public static StylePack Alternative { get; } = new("Alternative",
        0x1E2126, 0x262A30, 0x2D3239, 0x15181C, 0x464C56, 0xE6E8EB, 0x969CA2, 0xECD46E, 0x2F6092, 0xBF4A3A, 16);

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
                CheckBox or RadioButton => Check,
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
