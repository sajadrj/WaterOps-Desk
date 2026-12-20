using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace WaterOps;
public class AssetsModel(Desk db,Operations ops):PageModel
{
    public List<Equipment> Items=>db.Equipment.AsNoTracking().OrderBy(e=>e.Code).ToList();
    public Equipment? Selected;
    public List<Incident> History=[];
    public IActionResult OnGet(int? id){
        if(id!=null){
            Selected=db.Equipment.Find(id);
            if(Selected==null)return NotFound();
            History=ops.Search(equipment:id).ToList();
        }
        return Page();
    }
    public IActionResult OnPost(int id,string? code,string? name,string? kind,string? location){
        if(!User.IsInRole("مدیر"))return Forbid();
        code=code?.Trim().ToUpperInvariant();
        if(new[]{code,name,location}.Any(x=>string.IsNullOrWhiteSpace(x)||x.Length>100)
            || kind is not ("شیر" or "پمپ" or "کنتور") ||
            db.Equipment.Any(e=>e.Code==code && e.Id!=id)){
            ModelState.AddModelError("","مشخصات را کامل کنید. کد تجهیز باید یکتا باشد.");
            return OnGet(id==0?null:id);
        }
        var e=id==0?new Equipment{Code="",Name="",Type="",Location=""}:db.Equipment.Find(id);
        if(e==null)return NotFound();
        e.Code=code!;e.Name=name!.Trim();e.Type=kind;e.Location=location!.Trim();
        if(id==0)db.Add(e);
        db.SaveChanges();
        return RedirectToPage("/Equipment",new{id=e.Id});
    }
}
