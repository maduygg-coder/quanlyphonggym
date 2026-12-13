using BLL;
using DAL;
using Microsoft.EntityFrameworkCore;
var repo = new Repository(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db"));
var s = new GymService(repo);
void Assert(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
async Task Reject(Func<Task> f, string name)
{
    try { await f(); } catch (ArgumentException) { Assert(true, name); return; }
    throw new Exception(name);
}
await s.Init();
await s.Init();
Assert(await s.Login("admin", "Gym@123") && !await s.Login("admin", "x"), "login");
var a = await s.Read();
Assert(a.Members.Count == 8 && a.Plans.Count == 4, "seed");
var h = new HoiVien { HoTen = "Test", SoDT = "0911111111", NgaySinh = new(2001, 1, 1) };
var p = a.Plans.First();
await using var db = repo.Open();
await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER fail BEFORE INSERT ON HoaDon BEGIN SELECT RAISE(ABORT, 'test rollback'); END;");
try { await s.Pay(h, p, DateTime.Today); throw new Exception("trigger failed"); }
catch (DbUpdateException) { }
Assert(await db.HoiVien.CountAsync() == 8 && await db.DangKy.CountAsync() == 7 && await db.HoaDon.CountAsync() == 7, "rollback");
await db.Database.ExecuteSqlRawAsync("DROP TRIGGER fail");
h.Id = 0;
await s.Pay(h, p, DateTime.Today);
var b = await s.Read();
Assert(b.End(h.Id) == DateTime.Today.AddMonths(1), "register");
await s.Pay(h, p, b.End(h.Id));
var c = await s.Read();
Assert(c.End(h.Id) == b.End(h.Id).AddMonths(1), "renew");
Assert(c.Revenue(DateTime.Today, DateTime.Today.AddDays(1)) - a.Revenue(DateTime.Today, DateTime.Today.AddDays(1)) == 2 * p.Gia, "revenue");
await Reject(() => s.Delete(h.Id, true), "history");
await Reject(() => s.Save(new HoiVien { HoTen = "Test", NgaySinh = h.NgaySinh, SoDT = h.SoDT }), "duplicate");
await Reject(() => s.Save(new GoiTap { Ten = "X", Gia = 0, Thang = 1 }), "price");
var plan = new GoiTap { Ten = "New", Gia = 12, Thang = 2 };
await s.Save(plan); plan.Gia = 15; await s.Save(plan);
Assert((await s.Read()).Plans.Single(x => x.Id == plan.Id).Gia == 15, "update");
await s.Delete(plan.Id, false);
Assert((await s.Read()).Plans.Count == 4, "delete");
await using var sql = new Repository("", "Server=(localdb)\\MSSQLLocalDB;Database=GymManager;Trusted_Connection=True;TrustServerCertificate=True").Open();
File.WriteAllText("Schema.sql", sql.Database.GenerateCreateScript());
