using Microsoft.SemanticKernel;
using System.ComponentModel;
using DormitoryVinh.Models;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace DormitoryVinh.AI
{
    public class DormitoryVinhDbPlugin
    {
        private readonly KtxvinhContext _context;

        public DormitoryVinhDbPlugin(KtxvinhContext context)
        {
            _context = context;
        }

        // ===================================================================
        // 1. ĐẾM SỐ LƯỢNG PHÒNG
        // ===================================================================
        [KernelFunction("get_room_count")]
        [Description("Lấy tổng số lượng phòng KTX hiện đang hoạt động trong hệ thống")]
        public int GetRoomCount()
        {
            return _context.Rooms.Count(r => r.IsActive == true);
        }

        // ===================================================================
        // 2. TÌM KIẾM THÔNG TIN PHÒNG (Bằng số phòng)
        // ===================================================================
        [KernelFunction("search_room")]
        [Description("Tìm kiếm thông tin phòng KTX theo SỐ PHÒNG để biết GIÁ TIỀN, SỨC CHỨA và TÒA NHÀ.")]
        public string SearchRoom([Description("Số phòng cần tìm (Ví dụ: 101, 205)")] string roomNumber)
        {
            var room = _context.Rooms
                            .Include(r => r.Building)
                            .FirstOrDefault(r => r.RoomNumber.Contains(roomNumber));

            if (room == null)
                return $"Không tìm thấy phòng nào có số '{roomNumber}' trong hệ thống KTX.";

            return $"Phòng {room.RoomNumber} thuộc {room.Building?.Name ?? "Khu chưa rõ"}. Giá thuê: {room.Price:N0}đ/tháng. Sức chứa tối đa: {room.Capacity} sinh viên.";
        }

        // ===================================================================
        // 3. KIỂM TRA TRẠNG THÁI HỢP ĐỒNG (Thay cho Order)
        // ===================================================================
        [KernelFunction("check_contract_status")]
        [Description("Kiểm tra thông tin hợp đồng nội trú của sinh viên theo mã hợp đồng (ContractId)")]
        public string CheckContractStatus([Description("Mã hợp đồng cần kiểm tra")] int contractId)
        {
            var contract = _context.Contracts
                                .Include(c => c.Student)
                                .Include(c => c.Room)
                                .FirstOrDefault(c => c.Id == contractId);

            if (contract == null) return "Không tìm thấy hợp đồng này trên hệ thống.";

            string statusText = contract.Status == 1 ? "Đang chờ BQL duyệt" :
                               (contract.Status == 2 ? "Đang có hiệu lực (Đang nội trú)" : "Đã trả phòng hoặc Hủy");

            return $"Hợp đồng #{contractId} của sinh viên {contract.Student?.FullName} (Phòng {contract.Room?.RoomNumber}): Trạng thái hiện tại là '{statusText}'.";
        }

        // ===================================================================
        // 4. LỌC PHÒNG THEO GIÁ TIỀN
        // ===================================================================
        [KernelFunction("filter_rooms_by_price")]
        [Description("Lọc danh sách các phòng KTX có giá thuê nhỏ hơn hoặc bằng một mức giá cụ thể sinh viên yêu cầu")]
        public string FilterRoomsByPrice([Description("Mức giá tối đa")] int maxPrice)
        {
            var rooms = _context.Rooms
                            .Where(r => r.Price <= maxPrice && r.IsActive == true)
                            .OrderBy(r => r.Price)
                            .Take(5)
                            .ToList();

            if (!rooms.Any()) return $"Hiện không có phòng nào có giá dưới {maxPrice:N0}đ/tháng.";

            return $"Gợi ý các phòng có giá dưới {maxPrice:N0}đ/tháng: \n" +
                   string.Join("\n", rooms.Select(r => $"- Phòng {r.RoomNumber}: {r.Price:N0}đ"));
        }

        // ===================================================================
        // 5. LẤY THÔNG TIN THỜI TIẾT (Giữ nguyên làm tính năng vui vẻ)
        // ===================================================================
        [KernelFunction("get_weather")]
        [Description("Lấy thông tin dự báo thời tiết")]
        public string GetWeather([Description("Tên thành phố")] string city)
        {
            // Mặc định luôn ưu tiên thời tiết khu vực miền Trung cho sinh viên đi học
            string defaultCity = string.IsNullOrEmpty(city) ? "Vinh" : city;
            return $"Thời tiết tại {defaultCity} hôm nay: 28°C, Trời nắng đẹp ☀️. Rất thích hợp để phơi đồ ở ban công KTX!";
        }
    }
}