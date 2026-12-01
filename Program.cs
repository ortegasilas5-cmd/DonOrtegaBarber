
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalaoBeleza.Data;
using SalaoBeleza.Models;

var builder = WebApplication.CreateBuilder(args);

// Configuração do banco MySQL
var conexao = builder.Configuration.GetConnectionString("ConexaoMySQL");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        conexao,
        ServerVersion.AutoDetect(conexao)
    )
);

// Configuração de autenticação e usuários
builder.Services.AddIdentity<Usuario, IdentityRole<int>>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Configuração MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Criar funções e administrador inicial
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole<int>>>();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<Usuario>>();

    string[] funcoes = { "Administrador", "Gerente", "Cliente", "Comum" };

    foreach (var funcao in funcoes)
    {
        if (!await roleManager.RoleExistsAsync(funcao))
        {
            await roleManager.CreateAsync(new IdentityRole<int>(funcao));
        }
    }

    var emailAdmin = builder.Configuration["AdminInicial:Email"];
    var senhaAdmin = builder.Configuration["AdminInicial:Senha"];

    if (!string.IsNullOrWhiteSpace(emailAdmin) &&
        !string.IsNullOrWhiteSpace(senhaAdmin))
    {
        var administrador = await userManager.FindByEmailAsync(emailAdmin);

        if (administrador == null)
        {
            administrador = new Usuario
            {
                UserName = emailAdmin,
                Email = emailAdmin,
                Nome = "Administrador",
                Status = "Ativo",
                EmailConfirmed = true
            };

            var resultado = await userManager.CreateAsync(administrador, senhaAdmin);

            if (resultado.Succeeded)
            {
                await userManager.AddToRoleAsync(administrador, "Administrador");
            }
            else
            {
                throw new Exception(
                    "Erro ao criar administrador: " +
                    string.Join("; ", resultado.Errors.Select(e => e.Description))
                );
            }
        }
        else if (!await userManager.IsInRoleAsync(administrador, "Administrador"))
        {
            await userManager.AddToRoleAsync(administrador, "Administrador");
        }
    }
}

// Configuração das requisições HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
