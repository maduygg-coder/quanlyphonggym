using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
namespace DAL;

public class HoiVien
{
    public int Id { get; set; }
    public string HoTen { get; set; }
    public string SoDT { get; set; }
    public DateTime NgaySinh { get; set; }
    public string DiaChi { get; set; }
}
public class GoiTap
{
    public int Id { get; set; }
    public string Ten { get; set; }
    public int Thang { get; set; }
    public long Gia { get; set; }
    public bool DangBan { get; set; } = true;
}
public class DangKy
{
    public int Id { get; set; }
    public int HoiVienId { get; set; }
    public int GoiTapId { get; set; }
    public HoiVien HoiVien { get; set; }
    public GoiTap GoiTap { get; set; }
    public string TenGoi { get; set; }
    public DateTime BatDau { get; set; }
    public DateTime HetHan { get; set; } // Ngày đầu tiên không còn hiệu lực
}
public class HoaDon
{
    public int Id { get; set; }
    public int DangKyId { get; set; }
    public DangKy DangKy { get; set; }
    public DateTime NgayThu { get; set; }
    public long SoTien { get; set; }
}
public class TaiKhoan
{
    public int Id { get; set; }
    public string Ten { get; set; }
    public byte[] Salt { get; set; }
    public byte[] Hash { get; set; }
    public string VaiTro { get; set; }
}
public class GymDb(DbContextOptions<GymDb> options) : DbContext(options)
{
    public DbSet<HoiVien> HoiVien => Set<HoiVien>();
    public DbSet<GoiTap> GoiTap => Set<GoiTap>();
    public DbSet<DangKy> DangKy => Set<DangKy>();
    public DbSet<HoaDon> HoaDon => Set<HoaDon>();
    public DbSet<TaiKhoan> TaiKhoan => Set<TaiKhoan>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<HoiVien>().HasIndex(x => x.SoDT).IsUnique();
        b.Entity<GoiTap>().HasIndex(x => x.Ten).IsUnique();
        b.Entity<TaiKhoan>().HasIndex(x => x.Ten).IsUnique();
        b.Entity<HoaDon>().HasIndex(x => x.DangKyId).IsUnique();
        foreach (var e in b.Model.GetEntityTypes())
            foreach (var fk in e.GetForeignKeys()) fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
public interface IRepository
{
    GymDb Open();
}
public class Repository(string file, string sql = null) : IRepository
{
    public GymDb Open()
    {
        var o = new DbContextOptionsBuilder<GymDb>();
        if (string.IsNullOrWhiteSpace(sql))
            o.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = file, ForeignKeys = true }.ToString());
        else o.UseSqlServer(sql);
        return new GymDb(o.Options);
    }
}
