using DAL;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
namespace BLL;

public record Snapshot(List<HoiVien> Members, List<GoiTap> Plans, List<HoaDon> Bills)
{
    public DateTime End(int id) => Bills.Where(x => x.DangKy.HoiVienId == id)
        .Select(x => x.DangKy.HetHan).DefaultIfEmpty().Max();
    public string Status(int id) => End(id) == default ? "Chưa đăng ký" :
        End(id) > DateTime.Today ? "Còn hạn" : "Hết hạn";
    public long Revenue(DateTime start, DateTime end) =>
        Bills.Where(x => x.NgayThu >= start && x.NgayThu < end).Sum(x => x.SoTien);
}
public class GymService(IRepository repo)
{
    static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 150000, HashAlgorithmName.SHA256, 32);
    public async Task Init(bool demo = true)
    {
        await using var db = repo.Open();
        await db.Database.EnsureCreatedAsync();
        if (await db.TaiKhoan.AnyAsync()) return;
        var salt = RandomNumberGenerator.GetBytes(16);
        db.TaiKhoan.Add(new() { Ten = "admin", Salt = salt, Hash = Hash("Gym@123", salt), VaiTro = "Quản lý" });
        var plans = new GoiTap[]{
            new(){Ten="Cơ bản",Thang=1,Gia=450000},
            new(){Ten="Tiêu chuẩn",Thang=3,Gia=1200000},
            new(){Ten="Nâng cao",Thang=6,Gia=2200000},
            new(){Ten="Thành viên năm",Thang=12,Gia=4000000}};
        db.GoiTap.AddRange(plans);
        if (demo)
        {
            string[] names = ["Nguyễn Minh Anh", "Lê Quốc Huy", "Phạm Mai Chi", "Trần Hải Nam", "Đỗ Bảo Ngọc", "Vũ Gia Bảo", "Hoàng Thu Hà", "Lý Kim Oanh"];
            for (int i = 0; i < names.Length; i++)
            {
                var h = new HoiVien { HoTen = names[i], SoDT = "090000000" + i, NgaySinh = new(1995 + i, 5, 12), DiaChi = "Hà Nội" };
                db.Add(h);
                if (i == 7) continue;
                var p = plans[new[] { 1, 0, 2, 0, 3, 0, 1 }[i]];
                var day = DateTime.Today.AddMonths(-Math.Min(i, 5));
                db.Add(new HoaDon
                {
                    NgayThu = day,
                    SoTien = p.Gia,
                    DangKy = new()
                    {
                        HoiVien = h,
                        GoiTap = p,
                        TenGoi = p.Ten,
                        BatDau = day,
                        HetHan = day.AddMonths(p.Thang)
                    }
                });
            }
        }
        await db.SaveChangesAsync();
    }
    public async Task<bool> Login(string name, string password)
    {
        await using var db = repo.Open();
        var a = await db.TaiKhoan.SingleOrDefaultAsync(x => x.Ten == name);
        return a != null && CryptographicOperations.FixedTimeEquals(a.Hash, Hash(password, a.Salt));
    }
    public async Task<Snapshot> Read()
    {
        await using var db = repo.Open();
        return new(await db.HoiVien.OrderBy(x => x.HoTen).ToListAsync(),
            await db.GoiTap.OrderBy(x => x.Thang).ToListAsync(),
            await db.HoaDon.Include(x => x.DangKy).ThenInclude(d => d.HoiVien)
                .OrderByDescending(x => x.NgayThu).ThenByDescending(x => x.Id).ToListAsync());
    }
    static async Task Check(GymDb db, HoiVien h)
    {
        h.HoTen = h.HoTen.Trim(); h.SoDT = h.SoDT.Trim();
        if (h.HoTen.Length < 2 || h.NgaySinh.Date >= DateTime.Today ||
           !Regex.IsMatch(h.SoDT, @"^0[0-9]{9}$"))
            throw new ArgumentException("Kiểm tra họ tên, ngày sinh và SĐT gồm 10 số bắt đầu bằng 0.");
        if (await db.HoiVien.AnyAsync(x => x.SoDT == h.SoDT && x.Id != h.Id))
            throw new ArgumentException("Số điện thoại đã tồn tại.");
    }
    public async Task Save(HoiVien h)
    {
        await using var db = repo.Open();
        await Check(db, h);
        db.Update(h); await db.SaveChangesAsync();
    }
    public async Task Save(GoiTap p)
    {
        await using var db = repo.Open();
        p.Ten = p.Ten.Trim();
        if (p.Ten.Length < 1 || p.Thang < 1 || p.Thang > 120 || p.Gia <= 0 ||
           await db.GoiTap.AnyAsync(x => x.Id != p.Id && x.Ten == p.Ten))
            throw new ArgumentException("Tên gói cần riêng biệt, thời hạn 1–120 tháng và giá lớn hơn 0.");
        db.Update(p); await db.SaveChangesAsync();
    }
    public async Task Delete(int id, bool member)
    {
        await using var db = repo.Open();
        if (await db.DangKy.AnyAsync(x => member ? x.HoiVienId == id : x.GoiTapId == id))
            throw new ArgumentException("Đã có lịch sử giao dịch nên không thể xóa.");
        if (member) db.Remove(new HoiVien { Id = id }); else db.Remove(new GoiTap { Id = id });
        await db.SaveChangesAsync();
    }
    public async Task<int> Pay(HoiVien h, GoiTap chosen, DateTime expectedStart)
    {
        await using var db = repo.Open();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var p = await db.GoiTap.SingleAsync(x => x.Id == chosen.Id);
            if (!p.DangBan || p.Gia != chosen.Gia || p.Thang != chosen.Thang || p.Ten != chosen.Ten)
                throw new ArgumentException("Gói đã thay đổi, hãy chọn lại.");
            if (h.Id == 0)
            {
                await Check(db, h);
                db.Add(h); await db.SaveChangesAsync();
            }
            var end = await db.DangKy.Where(x => x.HoiVienId == h.Id).MaxAsync(x => (DateTime?)x.HetHan);
            var start = end > DateTime.Today ? end.Value : DateTime.Today;
            if (start != expectedStart) throw new ArgumentException("Kỳ tập đã thay đổi. Vui lòng tải lại.");
            var d = new DangKy { HoiVienId = h.Id, GoiTapId = p.Id, TenGoi = p.Ten, BatDau = start, HetHan = start.AddMonths(p.Thang) };
            db.Add(d); await db.SaveChangesAsync();
            var bill = new HoaDon { DangKyId = d.Id, NgayThu = DateTime.Now, SoTien = p.Gia };
            db.Add(bill); await db.SaveChangesAsync();
            await tx.CommitAsync();
            return bill.Id;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
