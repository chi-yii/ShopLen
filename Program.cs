using KitaShop.Data;
using KitaShop.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddMvcOptions(options =>
    {
        options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(
            _ => "Vui lòng nhập giá trị."
        );

        options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
            (value, fieldName) => "Giá trị vừa nhập không hợp lệ."
        );

        options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(
            fieldName => "Vui lòng nhập đầy đủ thông tin."
        );

        options.ModelBindingMessageProvider.SetMissingKeyOrValueAccessor(
            () => "Vui lòng nhập đầy đủ thông tin."
        );

        options.ModelBindingMessageProvider.SetUnknownValueIsInvalidAccessor(
            fieldName => "Giá trị không hợp lệ."
        );

        options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(
            value => "Giá trị không hợp lệ."
        );

        options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
            fieldName => "Vui lòng nhập số hợp lệ."
        );

        options.ModelBindingMessageProvider.SetMissingRequestBodyRequiredValueAccessor(
            () => "Vui lòng nhập đầy đủ thông tin."
        );
    });

builder.Services.AddDbContext<KitaShopContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IActivityLogService, ActivityLogService>();

builder.Services.AddHttpClient<IOpenAIChatService, OpenAIChatService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();