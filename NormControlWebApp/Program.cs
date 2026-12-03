using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using NormControlBusinessLogic.BusinessLogic;
using NormControlBusinessLogic.Configs;
using NormControlBusinessLogic.Interfaces;
using NormControlBusinessLogic.Services;
using NormControlContracts.BusinessLogicContracts;
using NormControlContracts.StoragesContracts;
using NormControlDatabaseImplement;
using NormControlDatabaseImplement.Storages;
using NormControlBusinessLogic.Checkers;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSession();

builder.Services.Configure<LdapAuthOptions>(
    builder.Configuration.GetSection("LdapAuth"));

builder.Services.AddScoped<ILdapAuthService, LdapAuthService>();

builder.Services.Configure<ProcessedMailRegistryOptions>(builder.Configuration.GetSection("ProcessedMailRegistry"));

builder.Services.AddSingleton<IProcessedMailRegistry, ProcessedMailRegistry>();

var databaseProvider = builder.Configuration.GetValue<string>("Database:Provider") ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<NormControlDbContext>(options =>
{
    if (string.Equals(databaseProvider, "Postgres", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(databaseProvider, "PostgreSQL", StringComparison.OrdinalIgnoreCase))
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

var pdfPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "pdfs");

builder.Services.Configure<FileStorageOptions>(options =>
{
    options.PdfFolderPath = pdfPath;
});

builder.Services.Configure<MailImportSettings>(builder.Configuration.GetSection("MailImportSettings"));
builder.Services.Configure<LdapAuthOptions>(builder.Configuration.GetSection("LdapAuth"));

builder.Services.AddScoped<ITemplateCategoryStorage, TemplateCategoryStorage>();
builder.Services.AddScoped<ITemplateStorage, TemplateStorage>();
builder.Services.AddScoped<IMailProviderStorage, MailProviderStorage>();
builder.Services.AddScoped<IMailAccountStorage, MailAccountStorage>();
builder.Services.AddScoped<IUserStorage, UserStorage>();
builder.Services.AddScoped<IRoleStorage, RoleStorage>();
builder.Services.AddScoped<IStudentStorage, StudentStorage>();
builder.Services.AddScoped<IWorkStorage, WorkStorage>();
builder.Services.AddScoped<IWorkVersionStorage, WorkVersionStorage>();
builder.Services.AddScoped<IRemarksStorage, RemarksStorage>();
builder.Services.AddScoped<ICommentStorage, CommentStorage>();

builder.Services.AddScoped<IMailImportService, DefaultMailImportService>();
builder.Services.AddScoped<IMailConnectionTester, MailConnectionTester>();
builder.Services.AddScoped<IMailSettingsProvider, MailSettingsProvider>();
builder.Services.AddScoped<IAppMailSender, AppMailSender>();
builder.Services.AddScoped<ILdapAuthService, LdapAuthService>();

builder.Services.AddScoped<ITemplateCategoryLogic, TemplateCategoryLogic>();
builder.Services.AddScoped<ITemplateLogic, TemplateLogic>();
builder.Services.AddScoped<IWorkVersionLogic, WorkVersionLogic>();
builder.Services.AddScoped<ICommentLogic, CommentLogic>();
builder.Services.AddScoped<IStudentLogic, StudentLogic>();
builder.Services.AddScoped<IWorkLogic, WorkLogic>();
builder.Services.AddScoped<IUserLogic, UserLogic>();
builder.Services.AddScoped<IRoleLogic, RoleLogic>();
builder.Services.AddScoped<IMailAccountLogic, MailAccountLogic>();
builder.Services.AddScoped<ITableOfContentsChecker, TableOfContentsChecker>();
builder.Services.AddScoped<IBibliographyChecker, BibliographyChecker>();
builder.Services.AddScoped<IDocumentStructureChecker, DocumentStructureChecker>();
builder.Services.AddScoped<ITableAndFigureNumberingChecker, TableAndFigureNumberingChecker>();
builder.Services.AddScoped<ILogicalSequenceChecker, LogicalSequenceChecker>();
builder.Services.AddScoped<IPageNumberingChecker, PageNumberingChecker>();
builder.Services.AddScoped<IDocumentAutoCheckService, DocumentAutoCheckService>();
builder.Services.AddScoped<IMailProviderLogic, MailProviderLogic>();
builder.Services.AddScoped<IImportMailLogic, ImportMailLogic>();
builder.Services.AddScoped<IRemarksLogic, RemarksLogic>();

var app = builder.Build();

var pathBase = builder.Configuration["PathBase"];

if (!string.IsNullOrWhiteSpace(pathBase))
{
    app.UsePathBase(pathBase);
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NormControlDbContext>();

    db.Database.EnsureCreated();

    var initialAdminLogin = app.Configuration["Auth:InitialAdminLogin"];
    if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Auth:UseDevelopmentLogin")
        && !string.IsNullOrWhiteSpace(app.Configuration["Auth:DevelopmentPassword"]))
    {
        initialAdminLogin = app.Configuration["Auth:DevelopmentLogin"];
    }

    SeedInitialData(db, initialAdminLogin);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".ftl"] = "text/plain";

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(builder.Environment.WebRootPath, "pdfjs", "web", "locale")),
    RequestPath = "/pdfjs/web/locale",
    ServeUnknownFileTypes = true,
    ContentTypeProvider = contentTypeProvider
});

app.UseRouting();
app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();

static void SeedInitialData(NormControlDbContext db, string? initialAdminLogin)
{
    var adminRoleId = GetOrCreateRole(db, "Admin");
    GetOrCreateRole(db, "Teacher");

    var adminLogin = initialAdminLogin?.Trim();
    if (!string.IsNullOrEmpty(adminLogin) && !db.Users.Any(x => x.Login == adminLogin))
    {
        db.Users.Add(new NormControlDatabaseImplement.Models.User
        {
            FullName = "Администратор NormControl",
            Login = adminLogin,
            RoleId = adminRoleId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            MailAccountId = null
        });

        db.SaveChanges();
    }

    if (!db.TemplateCategories.Any(x => x.Name == "Общие"))
    {
        db.TemplateCategories.Add(new NormControlDatabaseImplement.Models.TemplateCategory
        {
            Name = "Общие"
        });

        db.SaveChanges();
    }
}

static int GetOrCreateRole(NormControlDbContext db, string roleName)
{
    var role = db.Roles.FirstOrDefault(x => x.Name == roleName);

    if (role != null)
        return role.Id;

    role = new NormControlDatabaseImplement.Models.Role
    {
        Name = roleName
    };

    db.Roles.Add(role);
    db.SaveChanges();

    return role.Id;
}