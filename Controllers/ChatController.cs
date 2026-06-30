using KitaShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class ChatController : Controller
    {
        private readonly IOpenAIChatService _openAIChatService;
        private readonly ILogger<ChatController> _logger;

        public ChatController(IOpenAIChatService openAIChatService, ILogger<ChatController> logger)
        {
            _openAIChatService = openAIChatService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Ask([FromBody] ChatRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return Json(new
                {
                    success = false,
                    reply = "Mình chưa nhận được nội dung câu hỏi."
                });
            }

            try
            {
                var reply = await _openAIChatService.AskAsync(request.Message, cancellationToken);

                return Json(new
                {
                    success = true,
                    reply
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi ngoài dự kiến ở ChatController.");

                return Json(new
                {
                    success = true,
                    reply = "Mình có thể hỗ trợ về sản phẩm, khuyến mãi, phí ship và đơn hàng. Bạn thử hỏi cụ thể hơn nhé."
                });
            }
        }
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
    }
}