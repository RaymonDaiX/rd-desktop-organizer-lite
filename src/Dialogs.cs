using Microsoft.Win32;
namespace GridDesk;
internal class PanelWindow:Window
{
    protected readonly StackPanel Contents=new();
    protected readonly StackPanel Buttons=Row();
    protected readonly Button SaveButton;
    protected readonly DockPanel Footer=new();
    protected PanelWindow(string title,string subtitle,int width,string ok)
    {
        Style=(Style)Application.Current.FindResource(typeof(Window));
        Title=title+" · RD-Grid";WindowStartupLocation=WindowStartupLocation.CenterOwner;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;
        Width=width;SizeToContent=SizeToContent.Height;AllowsTransparency=true;Background=Brushes.Transparent;
        var root=new StackPanel();
        var header=new DockPanel{Background=Brushes.Transparent}.Gap(26,21,19,18);
        header.MouseLeftButtonDown+=(_,e)=>{if(e.LeftButton==MouseButtonState.Pressed)DragMove();};
        header.Dock(Btn("close","关闭",Close,size:19),Dock.Right);
        var text=new StackPanel{Children={Label(title,21,Dark,true),Label(subtitle,12,Muted).Gap(0,5)}};
        header.Dock(text);root.Children.Add(header);
        root.Children.Add(Contents.Gap(26,0,26,22));
        var cancel=Btn("","取消",Close,"取消");cancel.IsCancel=true;
        SaveButton=Btn("",ok,Accept,ok,true);SaveButton.IsDefault=true;SaveButton.MinWidth=84;
        Buttons.Children.Add(cancel.Gap(0,0,8));Buttons.Children.Add(SaveButton);
        Buttons.HorizontalAlignment=HorizontalAlignment.Right;
        Footer.Dock(Buttons,Dock.Right);
        root.Children.Add(new Border{BorderThickness=new Thickness(0,1,0,0),BorderBrush=Skin.Line,
            Padding=new Thickness(24,14,24,16),Child=Footer});
        Content=new Border{Child=root,CornerRadius=new CornerRadius(20),Background=Skin.Panel,
            Effect=new System.Windows.Media.Effects.DropShadowEffect{ShadowDepth=3,BlurRadius=20,Opacity=.25,Color=Ink("#14294B").Color},
            Margin=new Thickness(16)};
    }
    protected virtual void Accept()=>DialogResult=true;
    protected TextBox Input(string label,string value,int max)
    {
        Contents.Children.Add(Label(label,13,Dark,true));
        var text=new TextBox{Foreground=Skin.Text,CaretBrush=Skin.Text,Text=value,FontSize=15,Height=40,MaxLength=max,VerticalContentAlignment=VerticalAlignment.Center,
            Padding=new Thickness(10,0,10,0),BorderThickness=new Thickness(0),Background=Brushes.Transparent};
        var frame=new Border{BorderBrush=Skin.Line,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),Child=text,Background=Skin.Field};
        text.GotFocus+=(_,_)=>frame.BorderBrush=Blue;text.LostFocus+=(_,_)=>frame.BorderBrush=Skin.Line;
        Contents.Children.Add(frame.Gap(0,7));
        text.TextChanged+=(_,_)=>SaveButton.IsEnabled=text.Text.Trim().Length>0;
        Loaded+=(_,_)=>{text.Focus();text.SelectAll();};
        return text;
    }
    protected static StackPanel Swatches(string[] palette,int initial,Action<int> selected,bool folders)
    {
        var row=Row();
        for(int i=0;i<palette.Length;i++)
        {
            int index=i;
            var button=new Button{Width=43,Height=39,Padding=new Thickness(2),BorderBrush=Blue};
            button.Click+=(_,_)=>{Choose(index);selected(index);};
            row.Children.Add(button.Gap(0,0,7));
        }
        void Choose(int index)
        {
            for(int j=0;j<palette.Length;j++)
            {
                var b=(Button)row.Children[j];
                b.BorderThickness=new Thickness(j==index?1.5:0);
                b.Background=j==index?Skin.Highlight:Brushes.Transparent;
                b.Content=folders?Visuals.Folder(j,27):new Border{CornerRadius=new CornerRadius(14),Width=26,Height=26,Background=Ink(palette[j]),
                    Child=j==index?Ui.Icon("tick",16,Brushes.White):null};
            }
        }
        Choose(initial);return row;
    }
}

internal sealed class SectionDialog:PanelWindow
{
    readonly TextBox input;
    public string Value=>input.Text.Trim();
    public int ColorIndex {get;private set;}
    public SectionDialog(Section? g,int color):base(g==null?"新建分格":"编辑分格",g==null?"为新分格选择名称和标记":"更改当前分格的名称和标记",440,g==null?"创建":"保存")
    {
        ColorIndex=g?.Color??color;
        var mark=new Border{Width=38,Height=38,CornerRadius=new CornerRadius(12)};
        var name=Label(g?.Name??"新分格",17,Dark,true).Gap(12);
        var preview=new Border{CornerRadius=new CornerRadius(14),Padding=new Thickness(17,15,17,15),Child=Row(mark,name)};
        Contents.Children.Add(preview.Gap(0,0,0,18));
        void Update(int i)
        {
            ColorIndex=i;
            preview.Background=Ink("#10"+Ui.Colors[i][1..]);mark.Background=Ink("#1B"+Ui.Colors[i][1..]);
            mark.Child=Ui.Icon(g?.Kind??"custom",23,Ink(Ui.Colors[i]));
        }
        Update(ColorIndex);name.MaxWidth=255;
        input=Input("分格名称",name.Text,24);
        input.TextChanged+=(_,_)=>name.Text=Value;
        Contents.Children.Add(Label("标记颜色",13,Dark,true).Gap(0,16,0,6));
        Contents.Children.Add(Swatches(Ui.Colors,ColorIndex,Update,false));
    }
}
internal sealed class NameDialog:PanelWindow
{
    readonly Action<string> confirm;
    readonly TextBox input;
    public NameDialog(string title,string name,string hint,Action<string> apply):base(title,hint,462,title=="重命名"?"保存":"创建")
    {
        confirm=apply;input=Input("名称",name,240);
    }
    protected override void Accept()
    {
        try {confirm(input.Text.Trim());base.Accept();}
        catch(Exception ex){MessageBox.Show(this,ex.Message,"请检查名称或路径");}
    }
}


