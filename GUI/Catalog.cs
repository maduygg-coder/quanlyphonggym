namespace GUI;
class FrmHoiVien(GymService s, Snapshot d, Func<Task> reload) : Catalog(s, d, reload, true);
class FrmGoiTap(GymService s, Snapshot d, Func<Task> reload) : Catalog(s, d, reload, false);
class Catalog : Screen
{
    public Catalog(GymService s, Snapshot d, Func<Task> reload, bool member)
    {
        this.Txt(member ? "Tìm theo tên, mã hoặc số điện thoại" : "Tìm theo tên hoặc mã gói", 32, 78, 360, 10, Muted);
        var search = this.Input(32, 116, 310);
        var grid = this.Grid(180);
        int Id() => Convert.ToInt32(grid.CurrentRow?.Cells[0].Value);
        void Filter()
        {
            bool Match(string text) => text.Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase);
            if (member)
                grid.DataSource = d.Members.Where(h => Match($"{h.Id} {h.HoTen} {h.SoDT}")).Select(h => new
                {
                    Mã = h.Id,
                    Họ_tên = h.HoTen,
                    SĐT = h.SoDT,
                    Ngày_sinh = h.NgaySinh.ToString("dd/MM/yyyy"),
                    Trạng_thái = d.Status(h.Id),
                    Tập_đến = d.End(h.Id) == default ? "—" : d.End(h.Id).AddDays(-1).ToString("dd/MM/yyyy")
                }).ToList();
            else
                grid.DataSource = d.Plans.Where(p => Match($"{p.Id} {p.Ten}")).Select(p => new
                {
                    Mã = p.Id,
                    Tên_gói = p.Ten,
                    Tháng = p.Thang,
                    Giá = Money(p.Gia),
                    Trạng_thái = p.DangBan ? "Đang bán" : "Ngừng bán"
                }).ToList();
            grid.Columns[0].FillWeight = 40; grid.Columns[1].FillWeight = 160;
            foreach (DataGridViewColumn c in grid.Columns) c.HeaderText = c.Name.Replace('_', ' ');
        }
        async Task Edit(int id)
        {
            using var f = new Screen { ClientSize = new(450, 460), Text = member ? "Hội viên" : "Gói tập" };
            f.Txt(id == 0 ? "Thêm mới" : "Chỉnh sửa  /  #" + id, 30, 18, 370, 17, Lime, 45);
            Func<Task> save;
            if (member)
            {
                var fields = new MemberFields(f, 30, 75, d.Members.Find(h => h.Id == id));
                save = () => s.Save(fields.Value(id));
            }
            else
            {
                var p = d.Plans.Find(x => x.Id == id) ?? new GoiTap { Thang = 1 };
                f.Txt("Tên gói", 30, 75);
                var name = f.Input(30, 108, 380, p.Ten);
                f.Txt("Thời hạn (tháng)", 30, 150);
                var months = f.Input(30, 183, 380, p.Thang.ToString());
                f.Txt("Giá (đồng, nhập số nguyên)", 30, 225, 350);
                var price = f.Input(30, 258, 380, p.Gia.ToString());
                var active = f.Put(new CheckBox { Text = "Đang bán", Checked = p.DangBan }, 30, 315, 320, 35);
                save = () => s.Save(new GoiTap { Id = id, Ten = name.Text, Thang = int.Parse(months.Text), Gia = long.Parse(price.Text), DangBan = active.Checked });
            }
            f.AcceptButton = f.Btn("Lưu thông tin", 30, 390, 380, async () => { await save(); f.DialogResult = DialogResult.OK; }, true);
            if (f.ShowDialog(TopLevelControl) == DialogResult.OK) await reload();
        }
        this.Btn("+  Thêm mới", 400, 110, 150, () => Edit(0), true);
        var edit = this.Btn("Chỉnh sửa", 565, 110, 140, () => Id() > 0 ? Edit(Id()) : Task.CompletedTask);
        var del = this.Btn("Xóa", 720, 110, 140, async () =>
        {
            int id = Id();
            if (id > 0 && Confirm("Xóa dòng " + grid.CurrentRow.Cells[1].Value + "?"))
            {
                await s.Delete(id, member); await reload();
            }
        });
        grid.SelectionChanged += (_, _) => edit.Enabled = del.Enabled = grid.SelectedRows.Count > 0;
        Shown += (_, _) => Filter(); search.TextChanged += (_, _) => Filter();
    }
}
class MemberFields
{
    readonly TextBox name, phone, address;
    readonly DateTimePicker birth;
    public MemberFields(Control p, int x, int y, HoiVien h = null)
    {
        p.Txt("Họ và tên", x, y);
        name = p.Input(x, y + 33, 380, h?.HoTen ?? "");
        p.Txt("Số điện thoại", x, y + 75);
        phone = p.Input(x, y + 108, 380, h?.SoDT ?? "");
        p.Txt("Ngày sinh", x, y + 150);
        birth = p.Date(x, y + 183, h?.NgaySinh ?? DateTime.Today.AddYears(-20));
        p.Txt("Địa chỉ", x, y + 225);
        address = p.Input(x, y + 258, 380, h?.DiaChi ?? "");
    }
    public HoiVien Value(int id = 0) => new() { Id = id, HoTen = name.Text, SoDT = phone.Text, NgaySinh = birth.Value.Date, DiaChi = address.Text.Trim() };
}
