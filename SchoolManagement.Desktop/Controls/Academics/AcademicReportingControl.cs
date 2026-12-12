using SchoolManagement.Infrastructure.Services;
namespace SchoolManagement.Desktop.Controls.Academics;
public sealed class AcademicReportingControl : UserControl
{
    private readonly AcademicReportingService service;
    private readonly ComboBox first=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=260};
    private readonly ComboBox second=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=260};
    private readonly DataGridView grid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells,AutoGenerateColumns=true};
    private readonly bool links;
    private bool busy;
    public AcademicReportingControl(AcademicReportingService service,bool links)
    {
        this.service=service;this.links=links;
        var toolbar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(8),WrapContents=true};
        var action=new Button{Text=links?"Save link":"Load results",AutoSize=true};
        var refresh=new Button{Text="Refresh",AutoSize=true};
        toolbar.Controls.Add(new Label{Text=links?"Teacher":"Class",AutoSize=true,Margin=new Padding(4,9,4,0)});toolbar.Controls.Add(first);
        toolbar.Controls.Add(new Label{Text=links?"User account":"Exam",AutoSize=true,Margin=new Padding(4,9,4,0)});toolbar.Controls.Add(second);toolbar.Controls.Add(action);toolbar.Controls.Add(refresh);
        if(links){var unlink=new Button{Text="Unlink",AutoSize=true};toolbar.Controls.Add(unlink);unlink.Click+=async(_,_)=>await Run(async()=>{await service.LinkAsync(Id(first),null);await Reload();});}
        Controls.Add(grid);Controls.Add(toolbar);
        Load+=async(_,_)=>await Run(Reload);
        refresh.Click+=async(_,_)=>await Run(Reload);
        first.SelectedIndexChanged+=async(_,_)=>{if(!links&&!busy) await Run(async()=>{grid.DataSource=null;Bind(second,await service.ExamsAsync(Id(first)));});};
        second.SelectedIndexChanged+=(_,_)=>{if(!links&&!busy)grid.DataSource=null;};
        action.Click+=async(_,_)=>await Run(async()=>{if(links){await service.LinkAsync(Id(first),Id(second));await Reload();}else grid.DataSource=await service.ResultsAsync(Id(first),Id(second));});
    }
    private static int Id(ComboBox box)=>box.SelectedItem is ReportOption option?option.Id:throw new InvalidOperationException("Select an option first.");
    private static void Bind(ComboBox box,List<ReportOption> options){box.DisplayMember=nameof(ReportOption.Name);box.ValueMember=nameof(ReportOption.Id);box.DataSource=options;}
    private async Task Reload(){grid.DataSource=null;if(links){Bind(first,await service.TeachersAsync());Bind(second,await service.AccountsAsync());grid.DataSource=await service.LinksAsync();}else{Bind(first,await service.ClassesAsync());Bind(second,first.SelectedItem is ReportOption o?await service.ExamsAsync(o.Id):new List<ReportOption>());}}
    private async Task Run(Func<Task> action){if(busy)return;busy=true;try{await action();}catch(Exception ex){if(!IsDisposed)MessageBox.Show(this,ex.Message,"Academic report",MessageBoxButtons.OK,MessageBoxIcon.Warning);}finally{busy=false;}}
}
