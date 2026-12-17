using Noesis;
using SeapowerUI;
using UI;
using static UI.NativeUi;
namespace SeaPower.GameBridge;

internal static class UiGallery
{
    static SeapowerUI.Window? window;
    static bool alternative;
    internal static object Open(GameCommand command)
    {
        MenuControls.RequireConfirm(command);
        if (MainGameView.Instance?.IsVisible != true ||
            Singleton<WindowHostManager>.Instance.CurrentHost?.AssociatedObject is not UIElement host)
            throw new InvalidOperationException("Open the encyclopedia first.");
        var pack = alternative ? StylePack.Alternative : StylePack.Vanilla;
        var tabs = WidgetGallery.StyledPage(pack,host);
        var details = Text("Expanded row details");
        var toggle = Disclosure("Inventory",true,open => details.Visibility = open ? Visibility.Visible : Visibility.Collapsed);
        var item = Stack(toggle,details,Divider(),FormRow("Step",NumberStepper(10,0,100,1,_=>{}, "px")),
            FormRow("Selection",Choice(new[]{"Automatic","Manual"},s=>s)),Divider(),
            Wrap(Check("Enabled",true),Check("Disabled",false),TriState("Inherited",null),Toggle("Active",true)),
            Wrap(Radio("Primary","Sample",true),Radio("Secondary","Sample",false)),
            Wrap(Button("Apply",()=>{},true),Button("Cancel",()=>{})));
        tabs.Items.Add(new TabItem { Header="Rows",Content=pack.Apply(item) });
        if(window?.IsVisible==true) window.Content=tabs;
        else {
            window=Window("SharedUiGallery","Controls",tabs,1040,760);
            WindowHostCommands.OpenWindowCommand.Execute(window,host);
        }
        alternative=!alternative;
        return new {ok=true,theme=pack.Name};
    }
}
