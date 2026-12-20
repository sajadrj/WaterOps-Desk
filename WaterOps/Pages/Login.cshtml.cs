using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace WaterOps;

public class LoginModel(ILogger<LoginModel> log) : PageModel
{
    public static readonly Dictionary<string,string> Roles=new(){
        ["admin"]="مدیر",["operator"]="اپراتور",["tech1"]="تعمیرکار",["tech2"]="تعمیرکار"};
    static readonly PasswordHasher<string> Hasher=new();
    static readonly Dictionary<string,string> Hashes=Roles.Keys.ToDictionary(
        k=>k,k=>Hasher.HashPassword(k,"Water-"+k+"!"));
    public async Task<IActionResult> OnPostAsync(string? account,string? password,string? returnUrl)
    {
        if(account==null || !Hashes.TryGetValue(account,out var hash) ||
           Hasher.VerifyHashedPassword(account,hash,password??"")==PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("","نام کاربری یا رمز عبور درست نیست.");
            return Page();
        }
        var identity=new ClaimsIdentity(new[]{new Claim(ClaimTypes.Name,account),
            new Claim(ClaimTypes.Role,Roles[account])},"Desk");
        await HttpContext.SignInAsync("Desk",new ClaimsPrincipal(identity));
        log.LogInformation("Signed in {Account}",account);
        return LocalRedirect(Url.IsLocalUrl(returnUrl)?returnUrl!:"/");
    }
    public async Task<IActionResult> OnPostLogoutAsync(){
        await HttpContext.SignOutAsync("Desk");
        return RedirectToPage("/Login");
    }
}
