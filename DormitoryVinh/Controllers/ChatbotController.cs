using Microsoft.AspNetCore.Mvc;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.Google;
using DormitoryVinh.Models;  // Giữ nguyên namespace Models của bạn
using DormitoryVinh.AI;      // Giữ nguyên namespace chứa Plugin
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;
using System;

namespace DormitoryVinh.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatbotController : ControllerBase
    {
        // Nhớ đảm bảo tên Context khớp với project của bạn (vd: KtxvinhContext hoặc ApplicationDbContext)
        private readonly KtxvinhContext _context;
        private readonly string? _apiKey;

        // Dùng bản Flash Lite để phản hồi cực nhanh, phù hợp cho Chatbot hỏi đáp
        private readonly string _modelId = "gemini-2.5-flash";

        public ChatbotController(KtxvinhContext context, IConfiguration configuration)
        {
            _context = context;
            _apiKey = configuration["Gemini:ApiKey"];
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] UserQuery request)
        {
            // 1. Kiểm tra API Key
            if (string.IsNullOrEmpty(_apiKey))
            {
                return BadRequest(new { error = "Chưa cấu hình Gemini API Key trong appsettings.json" });
            }

            // 2. Khởi tạo Kernel (Bộ não AI)
            var builder = Kernel.CreateBuilder();
            try
            {
                builder.AddGoogleAIGeminiChatCompletion(
                    modelId: _modelId,
                    apiKey: _apiKey
                );
            }
            catch (Exception)
            {
                return StatusCode(500, new { error = "Lỗi thư viện AI. Hãy kiểm tra lại gói NuGet 'Microsoft.SemanticKernel.Connectors.Google'." });
            }

            // 3. Nạp Plugin (LƯU Ý: Đổi DormitoryVinhDbPlugin thành KyTucXaPlugin trong file AI/KyTucXaPlugin.cs)
            builder.Plugins.AddFromObject(new DormitoryVinhDbPlugin(_context), "KyTucXaDb");

            var kernel = builder.Build();
            var chatService = kernel.GetRequiredService<IChatCompletionService>();

            // 4. Thiết lập Prompt (Kịch bản "Nhập vai" cho AI)
            var history = new ChatHistory();
            history.AddSystemMessage(string.Join(Environment.NewLine,
                "Bạn là chuyên viên tư vấn của Ban Quản lý Ký túc xá Đại học Vinh.",
                "NHIỆM VỤ CỦA BẠN:",
                "- Trả lời các câu hỏi của sinh viên một cách ngắn gọn, thân thiện, rõ ràng bằng tiếng Việt.",
                "- Cung cấp thông tin về Tình trạng phòng (còn trống/đã đầy), Giá tiền phòng/tháng, và Sức chứa của phòng.",
                "- Ví dụ chuẩn: 'Dạ chào bạn, Phòng 101 thuộc Khu A1 hiện đang còn trống 2 chỗ. Giá phòng là 250.000đ/tháng. Bạn có thể làm thủ tục đăng ký trên website ạ.'",
                "- TỪ CHỐI BỊA ĐẶT: Nếu sinh viên hỏi thông tin phòng không có trong dữ liệu hệ thống, hãy nói: 'Dạ, hiện tại Ban quản lý chưa có thông tin về phòng này, bạn vui lòng kiểm tra lại số phòng giúp mình nhé.'",
                "- KHÔNG TỰ Ý ĐỊNH GIÁ: Tuyệt đối không tự bịa ra giá tiền phòng nếu cơ sở dữ liệu không cung cấp."
            ));

            // Thêm câu hỏi của Sinh viên vào lịch sử chat
            history.AddUserMessage(request.Question);

            // 5. Cấu hình thực thi
            var settings = new GeminiPromptExecutionSettings
            {
                // Cho phép AI tự động gọi các hàm (functions) trong KyTucXaPlugin để truy vấn Database
                ToolCallBehavior = GeminiToolCallBehavior.AutoInvokeKernelFunctions,
                // Giảm Temperature xuống 0.1 để AI nói chuyện nghiêm túc, chuẩn xác theo Data, bớt tính "văn vở"
                Temperature = 0.1
            };

            // 6. Gọi AI trả lời
            try
            {
                var result = await chatService.GetChatMessageContentAsync(history, settings, kernel);
                return Ok(new { answer = result.Content });
            }
            catch (Exception ex)
            {
                string loi = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                Console.WriteLine($"[AI ERROR]: {loi}");

                if (loi.Contains("429") || loi.Contains("Too Many Requests"))
                {
                    return Ok(new { answer = "Hệ thống KTX đang có quá nhiều sinh viên truy cập. Bạn vui lòng đợi 1 phút rồi hỏi lại nhé!" });
                }
                if (loi.Contains("404"))
                {
                    return Ok(new { error = $"Lỗi Model ID: '{_modelId}' không hợp lệ hoặc API Key không hỗ trợ mô hình này." });
                }

                return Ok(new { error = $"Lỗi kết nối AI: {loi}" });
            }
        }
    }

    public class UserQuery
    {
        public string? Question { get; set; }
    }
}