using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace WaterOps;

public enum Priority { عادی, بالا, فوری }
public enum Stage { New, Reviewing, Resolved }

public static class Labels
{
    public static string Fa(this Stage s) => s switch {
        Stage.New => "ثبت‌شده", Stage.Reviewing => "در حال بررسی",
        Stage.Resolved => "رفع‌شده", _ => throw new ArgumentOutOfRangeException()
    };
    public static string Stamp(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime()
            .ToString("yyyy/MM/dd  HH:mm:ss", CultureInfo.GetCultureInfo("fa-IR"));
}

public class Equipment
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Type { get; set; }
    public required string Location { get; set; }
}

public class Incident
{
    public int Id { get; set; }
    public int EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    public required string Title { get; set; }
    public required string Description { get; set; }
    public Priority Priority { get; set; }
    [ConcurrencyCheck] public Stage Status { get; private set; } = Stage.New;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; private set; }
    public List<IncidentStatusChange> History { get; } = [];
    [ConcurrencyCheck] public string? Assignee { get; set; }
    public string? Creator { get; set; }
    public string Code => $"WO-{Id:0000}";
    public string? Advance(Stage? target, string? note)
    {
        if ((Status,target) is not ((Stage.New,Stage.Reviewing) or (Stage.Reviewing,Stage.Resolved)))
            return "این تغییر وضعیت مجاز نیست.";
        if (target==Stage.Resolved && string.IsNullOrWhiteSpace(note))
            return "اقدام انجام‌شده را توضیح دهید.";
        if (note?.Length > 1500) return "حداکثر ۱۵۰۰ نویسه مجاز است.";

        var now = DateTime.UtcNow;
        History.Add(new IncidentStatusChange { From=Status, To=target.Value,
            ChangedAt=now, Note=string.IsNullOrWhiteSpace(note) ? null : note.Trim() });
        Status=target.Value;
        if (Status==Stage.Resolved) ResolvedAt=now;
        return null;
    }
}

public class IncidentStatusChange
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Stage From { get; set; }
    public Stage To { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Actor { get; set; }
    public string? Note { get; set; }
}

public class Photo
{
    [Key, System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(Incident))]
    public int IncidentId { get; set; }
    public Incident Incident { get; set; } = null!;
    public required byte[] Data { get; set; }
    public required string Mime { get; set; }
}

public class Desk(DbContextOptions<Desk> options) : DbContext(options)
{
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Equipment>().HasIndex(e => e.Code).IsUnique();
        b.Entity<Equipment>().HasData(
            new Equipment { Id=1, Code="P-003", Name="پمپ شمارهٔ ۳", Type="پمپ", Location="ایستگاه شمالی" },
            new Equipment { Id=2, Code="V-012", Name="شیر قطع جریان", Type="شیر", Location="مخزن غربی" },
            new Equipment { Id=3, Code="M-007", Name="کنتور ورودی", Type="کنتور", Location="ایستگاه جنوبی" });
    }
}


