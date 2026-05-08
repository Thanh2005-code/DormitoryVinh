using DormitoryVinh.Models;
using DormitoryVinh.Utilities; // Nơi chứa VnPayLibrary
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace DormitoryVinh.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly KtxvinhContext _context;
        private readonly IConfiguration _configuration;

        public CheckoutController(KtxvinhContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // Hàm hỗ trợ loại bỏ dấu tiếng Việt (Dùng cho OrderInfo của VNPAY)
        private string RemoveDiacritics(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var normalizedString = text.Normalize(NormalizationForm.FormD);
            var stringBuilder = new StringBuilder();
            foreach (var c in normalizedString)
            {
                var unicodeCategory = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(c);
                }
            }
            return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        }

        // =========================================================
        // 1. GIAO DIỆN XÁC NHẬN ĐĂNG KÝ VÀ CHỌN CÁCH THANH TOÁN
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var studentId = HttpContext.Session.GetInt32("StudentId");
            if (studentId == null) return RedirectToAction("Login", "Access");

            var roomId = HttpContext.Session.GetInt32("SelectedRoomId");
            if (roomId == null) return RedirectToAction("Index", "Home");

            var student = await _context.Students.FindAsync(studentId);
            var room = await _context.Rooms.Include(r => r.Building).FirstOrDefaultAsync(r => r.Id == roomId);
            int registeredMonths = HttpContext.Session.GetInt32("RegisteredMonths") ?? 5;

            ViewBag.Student = student;
            ViewBag.Months = registeredMonths;
            ViewBag.TotalAmount = (room.Price) * registeredMonths;

            return View(room);
        }

        // =========================================================
        // 2. XỬ LÝ LƯU HỢP ĐỒNG & THANH TOÁN
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> PlaceOrder(string paymentMethod)
        {
            try
            {
                var studentId = HttpContext.Session.GetInt32("StudentId");
                var roomId = HttpContext.Session.GetInt32("SelectedRoomId");

                if (studentId == null || roomId == null)
                    return Json(new { status = false, message = "Phiên giao dịch hết hạn, vui lòng thao tác lại." });

                var room = await _context.Rooms.FindAsync(roomId);
                int registeredMonths = HttpContext.Session.GetInt32("RegisteredMonths") ?? 5;
                decimal totalAmount = (room.Price) * registeredMonths;

                // 1. TẠO HỢP ĐỒNG LƯU DATABASE
                var contract = new Contract
                {
                    StudentId = studentId.Value,
                    RoomId = roomId.Value,
                    StartDate = DateTime.Now,
                    EndDate = DateTime.Now.AddMonths(registeredMonths),
                    Note = "Thanh toán cọc phòng KTX",
                    Status = 0 // 0 = Chờ duyệt/Chờ thanh toán
                };
                _context.Contracts.Add(contract);
                await _context.SaveChangesAsync();

                // 2. TẠO HÓA ĐƠN THU TIỀN PHÒNG (Sử dụng bảng Invoice)
                var invoice = new Invoice
                {
                    RoomId = roomId.Value,
                    BillingMonth = DateTime.Now.ToString("MM/yyyy"),
                    OldElectricIndex = 0,
                    NewElectricIndex = 0,
                    ElectricPrice = 0,
                    OldWaterIndex = 0,
                    NewWaterIndex = 0,
                    WaterPrice = 0,
                    RoomFee = totalAmount,
                    ServiceFee = 0,
                    TotalAmount = totalAmount,
                    Status = false,       // false = Chưa thanh toán
                    CreatedDate = DateTime.Now,
                    Note = "Phương thức TT: " + paymentMethod
                };
                _context.Invoices.Add(invoice);
                await _context.SaveChangesAsync();

                // --- NẾU THANH TOÁN TRỰC TIẾP ---
                if (paymentMethod == "TrucTiep")
                {
                    // Xóa Session giỏ hàng
                    HttpContext.Session.Remove("SelectedRoomId");
                    HttpContext.Session.Remove("RegisteredMonths");

                    return Json(new { status = true, message = "Đăng ký thành công! Vui lòng đến BQL KTX để đóng tiền trong vòng 24h.", paymentMethod = "TrucTiep" });
                }

                // --- NẾU THANH TOÁN VNPAY ONLINE ---
                else if (paymentMethod == "VNPAY")
                {
                    // Gộp InvoiceId và ContractId vào vnp_TxnRef cách nhau bởi dấu gạch dưới "_"
                    string vnp_TxnRef = $"{invoice.Id}_{contract.Id}_{DateTime.Now.Ticks}";

                    string vnp_ReturnUrl = _configuration["VnPay:ReturnUrl"];
                    string vnp_Url = _configuration["VnPay:Url"];
                    string vnp_TmnCode = _configuration["VnPay:TmnCode"];
                    string vnp_HashSecret = _configuration["VnPay:HashSecret"];

                    VnPayLibrary vnpay = new VnPayLibrary();
                    vnpay.AddRequestData("vnp_Version", "2.1.0");
                    vnpay.AddRequestData("vnp_Command", "pay");
                    vnpay.AddRequestData("vnp_TmnCode", vnp_TmnCode);
                    vnpay.AddRequestData("vnp_Amount", ((long)(totalAmount * 100)).ToString());
                    vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
                    vnpay.AddRequestData("vnp_CurrCode", "VND");
                    vnpay.AddRequestData("vnp_IpAddr", HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1");
                    vnpay.AddRequestData("vnp_Locale", "vn");
                    vnpay.AddRequestData("vnp_OrderInfo", RemoveDiacritics($"Thanh toan tien KTX phong {room.RoomNumber}"));
                    vnpay.AddRequestData("vnp_OrderType", "other");
                    vnpay.AddRequestData("vnp_ReturnUrl", vnp_ReturnUrl);
                    vnpay.AddRequestData("vnp_TxnRef", vnp_TxnRef); // Mang theo ID hóa đơn và hợp đồng

                    string paymentUrl = vnpay.CreateRequestUrl(vnp_Url, vnp_HashSecret);

                    return Json(new { status = true, paymentUrl = paymentUrl, paymentMethod = "VNPAY" });
                }

                return Json(new { status = false, message = "Phương thức thanh toán không hợp lệ" });
            }
            catch (Exception ex)
            {
                return Json(new { status = false, message = $"Lỗi hệ thống: {ex.Message}" });
            }
        }

        // =========================================================
        // 3. VNPAY CALLBACK (Xử lý khi VNPAY trả kết quả về)
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> PaymentCallback()
        {
            var vnpayData = Request.Query;
            string vnp_HashSecret = _configuration["VnPay:HashSecret"];
            VnPayLibrary vnpay = new VnPayLibrary();

            foreach (var (key, value) in vnpayData)
            {
                if (!string.IsNullOrEmpty(key) && key.StartsWith("vnp_"))
                {
                    vnpay.AddResponseData(key, value);
                }
            }

            string vnp_ResponseCode = vnpay.GetResponseData("vnp_ResponseCode");
            string vnp_TransactionStatus = vnpay.GetResponseData("vnp_TransactionStatus");
            string vnp_SecureHash = vnpay.GetResponseData("vnp_SecureHash");
            string vnp_TxnRef = vnpay.GetResponseData("vnp_TxnRef"); // Lấy lại mã lúc gửi đi

            bool checkSignature = vnpay.ValidateSignature(vnp_SecureHash, vnp_HashSecret);

            if (checkSignature && vnp_ResponseCode == "00" && vnp_TransactionStatus == "00")
            {
                try
                {
                    // Tách vnp_TxnRef ra để lấy ID (Định dạng: InvoiceId_ContractId_Ticks)
                    string[] refData = vnp_TxnRef.Split('_');
                    if (refData.Length >= 2)
                    {
                        int invoiceId = int.Parse(refData[0]);
                        int contractId = int.Parse(refData[1]);

                        // 1. Kiểm tra và Cập nhật Hóa Đơn
                        var invoice = await _context.Invoices.FindAsync(invoiceId);

                        // Đảm bảo hóa đơn chưa được cập nhật trước đó (tránh lỗi F5 lại trang Callback)
                        if (invoice != null && invoice.Status == false)
                        {
                            invoice.Status = true; // true = Đã thanh toán
                            invoice.Note += " - Đã TT VNPAY lúc: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                            _context.Invoices.Update(invoice);

                            // 2. Cập nhật Hợp Đồng
                            var contract = await _context.Contracts.FindAsync(contractId);
                            if (contract != null)
                            {
                                contract.Status = 1; // 1 = Đã thanh toán / Có hiệu lực
                                _context.Contracts.Update(contract);

                                // 3. Tăng sức chứa Phòng (Chỉ tăng khi đã chắc chắn nhận được tiền)
                                var room = await _context.Rooms.FindAsync(contract.RoomId);
                                if (room != null)
                                {
                                    room.CurrentOccupancy += 1;
                                    _context.Rooms.Update(room);
                                }
                            }

                            await _context.SaveChangesAsync();
                        }
                    }

                    // Dọn dẹp Session giỏ hàng của SV
                    HttpContext.Session.Remove("SelectedRoomId");
                    HttpContext.Session.Remove("RegisteredMonths");

                    return RedirectToAction("PaymentSuccess");
                }
                catch
                {
                    return RedirectToAction("PaymentFail");
                }
            }

            return RedirectToAction("PaymentFail");
        }

        public IActionResult PaymentSuccess() => View();
        public IActionResult PaymentFail() => View();
    }
}