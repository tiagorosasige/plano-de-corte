using App.Services;
using VendaERP.Core;

var builder = WebApplication.CreateBuilder(args);


builder.Services.Configure<DBSettings>(builder.Configuration.GetSection("MongoConnection"));

builder.Services.AddSingleton<DBAccess>();

// Add services to the container.
builder.Services.AddControllersWithViews();

// Em desenvolvimento, deixa a página abrir na prévia do VS Code, mesmo com formulário protegido.
builder.Services.AddAntiforgery(o => o.SuppressXFrameOptionsHeader = builder.Environment.IsDevelopment());

// Com DADOS_DE_EXEMPLO=1, em desenvolvimento, tudo fica na memória e o banco do ERP nem é aberto.
var comExemplos = builder.Environment.IsDevelopment()
    && Environment.GetEnvironmentVariable("DADOS_DE_EXEMPLO") == "1";
builder.Services.AddSingleton<IOficinaStore>(servicos => comExemplos
    ? new MemoriaStore()
    : new MongoStore(servicos.GetRequiredService<DBAccess>()));
builder.Services.AddSingleton(servicos =>
{
    var oficina = new Oficina(servicos.GetRequiredService<IOficinaStore>());
    if (comExemplos) oficina.CriarExemplos();
    return oficina;
});
// Só com os exemplos: a prévia do VS Code não manda o cookie do formulário, então a conferência dele fica desligada.
if (comExemplos)
    builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(o =>
        o.Filters.Add(new Microsoft.AspNetCore.Mvc.IgnoreAntiforgeryTokenAttribute { Order = 2000 }));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Dashboard/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=PlanoDeCorte}/{action=Index}/{id?}");

app.Run();
