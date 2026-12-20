using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace WaterOps;

public class IndexModel(Operations ops) : PageModel
{
    [BindProperty(SupportsGet=true)] public string? Q {get;set;}
    [BindProperty(SupportsGet=true)] public Stage? Status {get;set;}
    [BindProperty(SupportsGet=true)] public Priority? Level {get;set;}
    [BindProperty(SupportsGet=true)] public string? Worker {get;set;}
    [BindProperty(SupportsGet=true)] public string? Sort {get;set;}
    [BindProperty(SupportsGet=true)] public int N {get;set;}=1;
    public List<Incident> Rows {get;private set;}=[];
    public int Total, Pages;
    IQueryable<Incident> Filter()=>ops.Search(Q,Status,Level,Worker,Sort);
    public void OnGet(){
        Total=Filter().Count();
        Pages=Math.Max(1,(Total+9)/10);
        N=Math.Clamp(N,1,Pages);
        Rows=Filter().Skip((N-1)*10).Take(10).ToList();
    }
    public IActionResult OnGetExcel()=>File(Operations.Excel(Filter().Include(i=>i.History).ToList()),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","WaterOps.xlsx");
}

public class CreateModel(Desk db, Operations ops) : PageModel
{
    [BindProperty] public int? EquipmentId { get; set; }
    [BindProperty] public Priority? Level { get; set; }
    [BindProperty] public string? Title { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public IFormFile? Image {get;set;}
    public List<Equipment> Items => db.Equipment.AsNoTracking().OrderBy(e=>e.Id).ToList();
    public IActionResult OnGet()=>User.IsInRole("تعمیرکار")?Forbid():Page();
    public IActionResult OnPost()
    {
        if(User.IsInRole("تعمیرکار"))return Forbid();
        if (!db.Equipment.Any(e=>e.Id==EquipmentId))
            ModelState.AddModelError("", "تجهیز معتبر انتخاب کنید.");
        if (Level is null || !Enum.IsDefined(Level.Value))
            ModelState.AddModelError("", "اولویت معتبر انتخاب کنید.");
        if (string.IsNullOrWhiteSpace(Title) || Title.Length>150)
            ModelState.AddModelError("", "عنوان را تا ۱۵۰ نویسه وارد کنید.");
        if (string.IsNullOrWhiteSpace(Description) || Description.Length>3000)
            ModelState.AddModelError("", "شرح مشکل را تا ۳۰۰۰ نویسه وارد کنید.");
        if(Image?.Length>3*1024*1024)ModelState.AddModelError("","حداکثر حجم تصویر ۳ مگابایت است.");
        if (!ModelState.IsValid) return Page();
        var item = new Incident { EquipmentId=EquipmentId!.Value, Priority=Level!.Value,
            Title=Title!.Trim(), Description=Description!.Trim(), Creator=User.Identity?.Name };
        if(Image!=null){
            using var ms=new MemoryStream();
            Image.CopyTo(ms);
            var bytes=ms.ToArray();
            string? type=bytes.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10})?"image/png":
                bytes.AsSpan().StartsWith(new byte[]{255,216,255})?"image/jpeg":null;
            if(type==null){ModelState.AddModelError("","فقط تصویر PNG یا JPEG مجاز است.");return Page();}
            db.Add(new Photo{Incident=item,Data=bytes,Mime=type});
        }
        db.Add(item);
        ops.Save(item,item.Creator,"created");
        return RedirectToPage("/Details", new { id=item.Id });
    }
}

public class DetailsModel(Desk db, Operations ops) : PageModel
{
    public Incident Item { get; private set; } = null!;
    [BindProperty] public string? Note { get; set; }
    public bool HasPhoto {get;private set;}
    private bool Load(int id)
    {
        Item = db.Incidents.Include(i=>i.Equipment).Include(i=>i.History)
            .SingleOrDefault(i=>i.Id==id)!;
        HasPhoto=db.Photos.Any(p=>p.IncidentId==id);
        return Item != null;
    }
    public IActionResult OnGet(int id) => Load(id) ? Page() : NotFound();
    public IActionResult OnGetPhoto(int id){
        Response.Headers["X-Content-Type-Options"]="nosniff";
        Response.Headers.CacheControl="no-store";
        return db.Photos.Find(id) is Photo p ? File(p.Data,p.Mime):NotFound();
    }
    IActionResult Commit(string action){
        if(ops.Save(Item,User.Identity?.Name,action) is string error){
            if(!Load(Item.Id))return NotFound();
            ModelState.AddModelError("",error);
            return Page();
        }
        return RedirectToPage("/Details",new{id=Item.Id});
    }
    public IActionResult OnPostAssign(int id,string? worker){
        if(User.IsInRole("تعمیرکار"))return Forbid();
        if(!Load(id))return NotFound();
        if(Item.Status==Stage.Resolved || worker is not ("tech1" or "tech2"))return BadRequest();
        Item.Assignee=worker;
        return Commit("assigned");
    }
    public IActionResult OnPost(int id, Stage? target)
    {
        if (!Load(id)) return NotFound();
        if (!Operations.CanWork(User,Item))return Forbid();
        if (!ModelState.IsValid) return Page();
        if (Item.Advance(target, Note) is string error)
        {
            ModelState.AddModelError("", error);
            return Page();
        }
        Item.History.Last().Actor=User.Identity?.Name;
        return Commit(Item.Status.ToString());
    }
}
