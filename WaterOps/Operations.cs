using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using System.Security.Claims;
namespace WaterOps;

public class Operations(Desk db, ILogger<Operations>? log=null)
{
    public static bool CanWork(ClaimsPrincipal user,Incident item) =>
        user.IsInRole("مدیر") || (user.IsInRole("تعمیرکار") && item.Assignee==user.Identity?.Name);

    public IQueryable<Incident> Search(string? text=null, Stage? status=null, Priority? level=null,
        string? worker=null,string? sort=null,int? equipment=null)
    {
        var q=db.Incidents.AsNoTracking().Include(x=>x.Equipment).AsQueryable();
        if(status!=null) q=q.Where(x=>x.Status==status);
        if(level!=null) q=q.Where(x=>x.Priority==level);
        if(equipment!=null) q=q.Where(x=>x.EquipmentId==equipment);
        if(worker!=null) q=q.Where(x=>x.Assignee==worker);
        if(!string.IsNullOrWhiteSpace(text)){
            var word=text.Trim();
            var code=word.ToUpperInvariant();
            int.TryParse(code.Replace("WO-",""),out var id);
            q=q.Where(x=>x.Title.Contains(word)||x.Equipment.Code.Contains(code)||x.Id==id);
        }
        return sort switch {
            "old"=>q.OrderBy(x=>x.CreatedAt).ThenBy(x=>x.Id),
            "priority"=>q.OrderByDescending(x=>x.Priority).ThenByDescending(x=>x.Id),
            "status"=>q.OrderBy(x=>x.Status).ThenByDescending(x=>x.Id),
            "asset"=>q.OrderBy(x=>x.Equipment.Code).ThenByDescending(x=>x.Id),
            _=>q.OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id)
        };
    }

    public string? Save(Incident item,string? actor,string action)
    {
        try {
            db.SaveChanges();
            log?.LogInformation("Incident {Id} {Action} by {Actor}, assigned to {Worker}",
                item.Id,action,actor,item.Assignee);
            return null;
        } catch(DbUpdateConcurrencyException){
            db.ChangeTracker.Clear();
            return "گزارش هم‌زمان تغییر کرده است. وضعیت و مسئول فعلی را بررسی کنید.";
        }
    }

    public static string Mttr(IEnumerable<Incident> items)
    {
        var times=items.Where(i=>i.ResolvedAt.HasValue)
            .Select(i=>(i.ResolvedAt!.Value-i.CreatedAt).TotalMinutes).ToList();
        if(times.Count==0)return "—";
        var avg=times.Average();
        return avg<60 ? $"{avg:0.#} دقیقه" : $"{avg/60:0.#} ساعت";
    }

    public static byte[] Excel(List<Incident> rows)
    {
        using var book=new XLWorkbook();
        var sheet=book.AddWorksheet("گزارش خرابی");
        sheet.RightToLeft=true;
        var line=0;
        void Add(params string[] values){
            ++line;
            for(int j=0;j<values.Length;j++) sheet.Cell(line,j+1).Value=values[j];
        }
        Add("کد","عنوان","کد تجهیز","نام تجهیز","اولویت","وضعیت","مسئول","ثبت","رفع","شرح","ثبت‌کننده","اقدام","زمان رفع به دقیقه");
        foreach(var i in rows)
            Add(i.Code,i.Title,i.Equipment.Code,i.Equipment.Name,i.Priority.ToString(),i.Status.Fa(),
                i.Assignee??"",i.CreatedAt.Stamp(),i.ResolvedAt?.Stamp()??"",i.Description,i.Creator??"",
                i.History.FirstOrDefault(c=>c.To==Stage.Resolved)?.Note??"",
                i.ResolvedAt is DateTime t ? (t-i.CreatedAt).TotalMinutes.ToString("0.0"):"");
        sheet.Columns(1,13).Width=24;
        sheet.Column(2).Width=46;
        sheet.Row(1).Style.Fill.BackgroundColor=XLColor.Teal;
        sheet.Row(1).Style.Font.FontColor=XLColor.White;
        sheet.SheetView.FreezeRows(1);
        sheet.RangeUsed()!.SetAutoFilter();
        var summary=book.AddWorksheet("خلاصه");
        summary.Cell("A1").Value="MTTR";
        summary.Cell("B1").Value=Mttr(rows);
        summary.Column(2).Width=24;
        using var stream=new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
}
