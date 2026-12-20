using Microsoft.EntityFrameworkCore;
using WaterOps;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages(o=>{
    o.Conventions.AuthorizeFolder("/");
    o.Conventions.AllowAnonymousToPage("/Login");
});
builder.Services.AddAuthentication("Desk").AddCookie("Desk",o=>{
    o.LoginPath="/Login";
    o.AccessDeniedPath="/Login";
    o.ExpireTimeSpan=TimeSpan.FromHours(8);
    o.Cookie.Name="WaterOps.Session";
});
builder.Services.AddScoped<Operations>();
builder.Services.AddDbContext<Desk>(o => o.UseSqlite(
    builder.Configuration.GetConnectionString("Desk") ?? "Data Source=waterops.db"));
var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<Desk>().Database.Migrate();
app.UseExceptionHandler(error=>error.Run(async ctx=>{
    ctx.Response.StatusCode=500;
    ctx.Response.ContentType="text/html; charset=utf-8";
    await ctx.Response.WriteAsync("<main dir=rtl>خطایی در پردازش رخ داد. <a href='/'>بازگشت به داشبورد</a></main>");
}));
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
