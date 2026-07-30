using Microsoft.EntityFrameworkCore;
using ProductManagementSystem.Models;
using System;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();


builder.Services.AddDbContext<ProdDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("dbcs")));


var app = builder.Build();

// ---- GLOBAL EXCEPTION HANDLING ----
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();   
}
else
{
    app.UseExceptionHandler("/Home/Error");  
    app.UseHsts();
}


app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Invoice}/{action=Create}/{id?}");

app.Run();
