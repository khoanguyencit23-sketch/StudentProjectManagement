using System.Text;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<DefenseDBContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DBConnection")));

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

// JWT Bearer (slide ch4)
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:SecretKey"]!))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();

// Swagger có nút "Authorize" để dán JWT token khi test
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT token (không cần chữ Bearer)"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] { }
        }
    });
});

var app = builder.Build();

// TẠM: tự áp dụng migration và tạo 1 tài khoản Admin đầu tiên để test.
// (Chạy "dotnet ef migrations add InitialCreate" trước khi chạy app lần đầu.)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DefenseDBContext>();

    if (db.Database.IsRelational())
    {
        db.Database.Migrate();          // SQL Server thật
    }
    else
    {
        db.Database.EnsureCreated();    // Database InMemory khi chạy integration test
    }

    if (!db.Users.Any(u => u.Role == "Admin"))
    {
        var admin = new User
        {
            Fullname = "System Admin",
            Email = builder.Configuration["SeedAdmin:Email"],
            Role = "Admin",
            IsActive = true,
            IsDeleted = false
        };

        admin.Password = new PasswordHasher<User>()
            .HashPassword(admin, builder.Configuration["SeedAdmin:Password"]!);

        db.Users.Add(admin);
        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Authentication luôn đứng TRƯỚC Authorization (slide ch4)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.Run();

// Cho phép project test dùng WebApplicationFactory<Program> (integration test, slide ch6)
public partial class Program { }
