using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WaterOps;

public class IncidentTests : IDisposable
{
    readonly SqliteConnection connection = new("Data Source=:memory:");
    readonly Desk db;
    Desk Open() => new(new DbContextOptionsBuilder<Desk>().UseSqlite(connection).Options);

    public IncidentTests()
    {
        connection.Open();
        db=Open();
        db.Database.Migrate();
    }

    CreateModel Form() => new(db,new Operations(db)) { PageContext=Context(), Title="افت فشار", EquipmentId=1,
        Description="فشار خروجی کم است", Level=Priority.بالا };

    PageContext Context()=>new(){HttpContext=new Microsoft.AspNetCore.Http.DefaultHttpContext{
        User=new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(new[]{
          new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role,"مدیر"),
          new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name,"admin")},"Desk"))}};
    DetailsModel Details(string? note=null)=>new(db,new Operations(db)){PageContext=Context(),Note=note};
    int Create()
    {
        Assert.IsType<RedirectToPageResult>(Form().OnPost());
        db.ChangeTracker.Clear();
        return db.Incidents.Single().Id;
    }

    [Fact] public void ValidFormStartsNew()
    {
        var before=DateTime.UtcNow;
        var i=db.Incidents.Find(Create())!;
        Assert.Equal(Stage.New,i.Status);
        Assert.Null(i.ResolvedAt);
        Assert.InRange(i.CreatedAt,before,DateTime.UtcNow);
    }

    [Fact] public void IncompleteFormIsRejected()
    {
        var form=Form();
        form.Title="  ";
        Assert.IsType<PageResult>(form.OnPost());
        Assert.False(form.ModelState.IsValid);
        Assert.Empty(db.Incidents);
    }

    [Fact] public void CannotSkipReview()
    {
        var id=Create();
        Assert.IsType<PageResult>(Details("done").OnPost(id,Stage.Resolved));
        db.ChangeTracker.Clear();
        Assert.Equal(Stage.New,db.Incidents.Single().Status);
        Assert.Empty(db.Set<IncidentStatusChange>());
    }

    [Fact] public void ResolutionRequiresActionAndRecordsBothSteps()
    {
        var id=Create();
        Details().OnPost(id,Stage.Reviewing);
        Assert.IsType<PageResult>(Details(" ").OnPost(id,Stage.Resolved));
        Assert.Null(db.Incidents.Single().ResolvedAt);
        Details("صافی تمیز شد").OnPost(id,Stage.Resolved);
        db.ChangeTracker.Clear();
        var i=db.Incidents.Include(x=>x.History).Single();
        Assert.Equal(Stage.Resolved,i.Status);
        var h=i.History.OrderBy(x=>x.Id).ToArray();
        Assert.Equal(2,h.Length);
        Assert.Equal((Stage.New,Stage.Reviewing),(h[0].From,h[0].To));
        Assert.Equal((Stage.Reviewing,Stage.Resolved),(h[1].From,h[1].To));
        Assert.Equal(i.ResolvedAt,h[1].ChangedAt);
        Assert.Equal("صافی تمیز شد",h[1].Note);
        Assert.NotNull(i.Advance(Stage.Reviewing,null));
    }

    [Fact] public void StaleUpdateLeavesOneHistoryRow()
    {
        var id=Create();
        using var other=Open();
        var stale=other.Incidents.Single();
        Details().OnPost(id,Stage.Reviewing);
        stale.Advance(Stage.Reviewing,null);
        Assert.Throws<DbUpdateConcurrencyException>(()=>other.SaveChanges());
        Assert.Single(db.Set<IncidentStatusChange>());
    }

    [Fact] public void FiltersCombineWithSearch()
    {
        var id=Create();
        Details().OnPost(id,Stage.Reviewing);
        var second=Form();
        second.Level=Priority.فوری;
        second.OnPost();
        var page=new IndexModel(new Operations(db));
        page.OnGet();
        Assert.NotEqual(id,page.Rows.First().Id);
        page.Status=Stage.Reviewing;
        page.Q="p-003";
        page.OnGet();
        Assert.Equal(id,Assert.Single(page.Rows).Id);
        page.Level=Priority.فوری;
        page.OnGet();
        Assert.Empty(page.Rows);
        page.Status=null;
        page.Q="فشار";
        page.OnGet();
        Assert.Single(page.Rows);
        page.Q="کنتور";
        page.OnGet();
        Assert.Empty(page.Rows);
    }

    public void Dispose() { db.Dispose(); connection.Dispose(); }
}

