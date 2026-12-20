const {chromium}=require('playwright-core');
const cp=require('node:child_process'),path=require('node:path'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'..');
const url='http://127.0.0.1:5289';
const db=path.join(require('node:os').tmpdir(),'waterops-test-'+Date.now()+'.db');
const app=cp.spawn("dotnet",["bin/Release/net10.0/WaterOps.dll","--urls",url],{cwd:path.join(root,"WaterOps"),windowsHide:true,env:{...process.env,ConnectionStrings__Desk:"Data Source="+db}});
app.stdout.pipe(process.stdout);app.stderr.pipe(process.stderr);
(async()=>{
let b;
try{
b=await chromium.launch({channel:'msedge',headless:true});
const p=await b.newPage({viewport:{width:1440,height:950}});
p.setDefaultTimeout(5000);
p.on('response',r=>{if(r.status()>=400)console.log(r.url(),r.status())});
for(let n=0;n<45;n++){try{await p.goto(url);break}catch{await new Promise(r=>setTimeout(r,250))}}
const shot=async n=>{await p.evaluate(()=>document.fonts.ready);if(process.env.SHOTS)await p.screenshot({path:path.join(root,'docs',n+'.png'),fullPage:true})};
const click=async selector=>{await Promise.all([p.waitForEvent('load'),p.click(selector)])};
const login=async name=>{await p.context().clearCookies();await p.goto(url+'/Login');await p.locator('[name=account]').fill(name);await p.fill('[name=password]','Water-'+name+'!');await click('form button');assert.equal(p.url(),url+'/')};
await login('operator');
await p.goto(url+'/Create');
await p.selectOption('#EquipmentId','1');
await p.selectOption('#Level',{label:'بالا'});
await p.fill('#Title','پمپ شمارهٔ ۳ فشارش افت کرده');
await p.fill('#Description','فشار خروجی پمپ در ایستگاه شمالی از ۴ به ۲ بار رسیده است.');
await p.setInputFiles('#Image',{name:'sample.png',mimeType:'image/png',buffer:Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=','base64')});
await shot(1);await click('main button');const details=p.url();assert.match(details,/Details/);
assert.equal((await p.request.get(details+'?handler=Photo')).headers()['content-type'],'image/png');
await click('main button:has-text("ارجاع")');
await p.goto(url+'/Index');await p.fill('#Q','P-003');await click('main button:has-text("اعمال")');await shot(2);
await login('tech2');await p.goto(details);assert.equal(await p.locator('#Note').count(),0);
await login('tech1');await p.goto(details);
await p.fill('#Note','فشار خروجی اندازه‌گیری شد.');await shot(3);await click('main button:has-text("شروع")');
await p.fill('#Note','صافی تمیز شد و فشار برگشت');await shot(4);await click('main button:has-text("ثبت رفع")');
assert.equal(await p.locator('article').count(),3);await shot(5);
await login('admin');await shot('dashboard');
await p.goto(url+'/Reports');assert.equal(await p.locator('tbody tr').count(),3);
const excel=await p.request.get(url+'/Index?handler=Excel');assert.equal((await excel.body()).subarray(0,2).toString(),'PK');
await p.goto(url+'/Equipment');await p.fill('[name=code]','V-99');await p.fill('[name=name]','شیر ورودی');await p.fill('[name=location]','غرب');await click('main button');assert.match(await p.innerText('main'),/شیر ورودی/);
await p.goto(url);await p.setViewportSize({width:390,height:844});await p.click('[title="تغییر پوسته"]');await shot('mobile');
assert.equal(await p.evaluate(()=>document.documentElement.scrollWidth),390);
console.log('PASS');
}finally{await b?.close();app.kill()}
})();
