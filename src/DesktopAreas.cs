using Forms=System.Windows.Forms;

namespace GridDesk;

// Converts every monitor's physical working area (excluding the taskbar) into the same logical coordinate
// space as WPF Window.Left/Top. The primary monitor maps exactly onto SystemParameters.WorkArea.
internal static class DesktopAreas
{
    public static IReadOnlyList<LayoutRect> WorkAreas()
    {
        var work=SystemParameters.WorkArea;
        var logicalPrimary=new LayoutRect(work.Left,work.Top,work.Width,work.Height);
        var screens=Forms.Screen.AllScreens;
        if(screens.Length==0)return new[]{logicalPrimary};
        var primary=Forms.Screen.PrimaryScreen ?? screens[0];
        var primaryArea=primary.WorkingArea;
        var primaryPhysical=new LayoutRect(primaryArea.Left,primaryArea.Top,primaryArea.Width,primaryArea.Height);
        var result=new List<LayoutRect>();
        foreach(var screen in screens.OrderByDescending(s=>s.Primary))
        {
            var area=screen.WorkingArea;
            result.Add(LoosePlacement.MapWorkArea(area.Left,area.Top,area.Width,area.Height,primaryPhysical,logicalPrimary));
        }
        return result.Count==0?new[]{logicalPrimary}:result;
    }
}
