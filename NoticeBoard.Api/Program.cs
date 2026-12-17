using Microsoft.Extensions.FileProviders;
using NoticeBoard.Application;
using NoticeBoard.Api.ExceptionHandlers;
using NoticeBoard.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var port = builder.Configuration["PORT"];
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddExceptionHandler<ExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Ydb")
    ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:Ydb."));
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();

    var frontendPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "NoticeBoard.Frontend"));
    var frontendFiles = new PhysicalFileProvider(frontendPath);
    app.Lifetime.ApplicationStopped.Register(frontendFiles.Dispose);

    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontendFiles });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = frontendFiles });
}

app.UseAuthorization();

app.MapControllers();

app.Run();
