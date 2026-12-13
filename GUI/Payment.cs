namespace GUI;
class FrmDangKy : Screen
{
    public FrmDangKy(GymService service, Snapshot d, Func<Task> reload)
    {
        ComboBox ListAt(int x, int y) => this.Put(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, x, y, 380, 32);
        this.Txt("01    Hội viên", 32, 95, 370, 14, Lime);
        var people = ListAt(32, 145);
        people.Items.Add("+  Thêm hội viên trong giao dịch");
        foreach (var h in d.Members) people.Items.Add($"{h.HoTen}   •   {h.SoDT}");
        var panel = this.Put(new Panel(), 32, 195, 390, 320);
        var fields = new MemberFields(panel, 0, 0);
        var status = this.Txt("", 32, 213, 380, 11, Muted, 90);
        this.Txt("02    Chọn gói tập", 480, 95, 380, 14, Lime);
        var plans = ListAt(480, 145);
        var available = d.Plans.Where(x => x.DangBan).ToList();
        foreach (var p in available) plans.Items.Add($"{p.Ten}   /   {p.Thang} tháng");
        var period = this.Txt("", 480, 210, 380, 12, null, 98);
        this.Txt("SỐ TIỀN CẦN THU", 480, 352, 380, 10, Muted);
        var amount = this.Txt("", 480, 390, 380, 22, Lime, 54);
        DateTime start = default;
        var pay = this.Btn("Xác nhận đã thu tiền", 480, 490, 380, async () =>
        {
            var h = people.SelectedIndex == 0 ? fields.Value() : d.Members[people.SelectedIndex - 1];
            var p = available[plans.SelectedIndex];
            if (!Confirm($"Đã thu {Money(p.Gia)} của {h.HoTen} cho gói {p.Ten}?")) return;
            int id = await service.Pay(h, p, start);
            MessageBox.Show($"Đã lưu hóa đơn #{id}.", "Thanh toán thành công");
            await reload();
        }, true);
        void Preview()
        {
            int i = people.SelectedIndex;
            panel.Visible = i == 0; status.Visible = i > 0;
            var end = i > 0 ? d.End(d.Members[i - 1].Id) : default;
            start = end > DateTime.Today ? end : DateTime.Today;
            status.Text = end == default ? "Chưa có kỳ tập" : $"{d.Status(d.Members[i - 1].Id)}\nNgày tập cuối của kỳ trước   {end.AddDays(-1):dd/MM/yyyy}";
            pay.Enabled = plans.SelectedIndex >= 0;
            if (!pay.Enabled) { period.Text = "Chưa có gói đang bán."; return; }
            var p = available[plans.SelectedIndex];
            period.Text = $"{(end == default ? "Đăng ký mới" : "Gia hạn")}\nTừ ngày   {start:dd/MM/yyyy}\nTập đến   {start.AddMonths(p.Thang).AddDays(-1):dd/MM/yyyy}";
            amount.Text = Money(p.Gia);
        }
        people.SelectedIndexChanged += (_, _) => Preview();
        plans.SelectedIndexChanged += (_, _) => Preview();
        people.SelectedIndex = 0;
        if (available.Count > 0) plans.SelectedIndex = 0;
    }
}
