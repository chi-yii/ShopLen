using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace KitaShop.Services
{
    public interface IOpenAIChatService
    {
        Task<string> AskAsync(string userMessage, CancellationToken cancellationToken = default);
    }

    public class OpenAIChatService : IOpenAIChatService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<OpenAIChatService> _logger;

        public OpenAIChatService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<OpenAIChatService> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<string> AskAsync(string userMessage, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userMessage))
            {
                return "Mình chưa nhận được nội dung câu hỏi.";
            }

            try
            {
                var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
                             ?? _configuration["OpenAI:ApiKey"];

                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    _logger.LogWarning("Thiếu OPENAI_API_KEY, chuyển sang fallback rule-based.");
                    return GetFallbackReply(userMessage);
                }

                var systemPrompt = """
                    Bạn là trợ lý CSKH của Kita Shop, một shop bán len sợi và phụ kiện đan handmade.
                    Nhiệm vụ:
                    - Trả lời ngắn gọn, thân thiện, bằng tiếng Việt.
                    - Ưu tiên hỗ trợ về: len sợi, kim đan/móc, mã giảm giá, phí ship, đơn hàng, sản phẩm nổi bật.
                    - Nếu không chắc dữ liệu thật trên website, hãy nói rõ là cần người dùng kiểm tra trên trang tương ứng.
                    - Không bịa giá, tồn kho, hay chính sách.
                    - Nếu câu hỏi không liên quan đến shop, vẫn trả lời lịch sự nhưng ngắn gọn.
                    """;

                var payload = new
                {
                    model = "gpt-5.4",
                    input = new object[]
                    {
                        new
                        {
                            role = "system",
                            content = new object[]
                            {
                                new { type = "input_text", text = systemPrompt }
                            }
                        },
                        new
                        {
                            role = "user",
                            content = new object[]
                            {
                                new { type = "input_text", text = userMessage }
                            }
                        }
                    }
                };

                using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                request.Content = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    "application/json");

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "OpenAI API lỗi {StatusCode}. Chuyển sang fallback. Body: {Body}",
                        response.StatusCode,
                        responseBody);

                    return GetFallbackReply(userMessage);
                }

                using var doc = JsonDocument.Parse(responseBody);
                var root = doc.RootElement;

                if (root.TryGetProperty("output_text", out var outputTextElement))
                {
                    var text = outputTextElement.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return text.Trim();
                    }
                }

                if (root.TryGetProperty("output", out var outputArray) &&
                    outputArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in outputArray.EnumerateArray())
                    {
                        if (!item.TryGetProperty("content", out var contentArray) ||
                            contentArray.ValueKind != JsonValueKind.Array)
                        {
                            continue;
                        }

                        foreach (var content in contentArray.EnumerateArray())
                        {
                            if (content.TryGetProperty("text", out var textNode))
                            {
                                var text = textNode.GetString();
                                if (!string.IsNullOrWhiteSpace(text))
                                {
                                    return text.Trim();
                                }
                            }
                        }
                    }
                }

                _logger.LogWarning("OpenAI không trả về output_text hợp lệ, chuyển sang fallback.");
                return GetFallbackReply(userMessage);
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogWarning(ex, "OpenAI timeout, chuyển sang fallback.");
                return GetFallbackReply(userMessage);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Lỗi HTTP khi gọi OpenAI, chuyển sang fallback.");
                return GetFallbackReply(userMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi không xác định khi gọi OpenAI, chuyển sang fallback.");
                return GetFallbackReply(userMessage);
            }
        }

        private static string GetFallbackReply(string message)
        {
            var text = message.Trim().ToLowerInvariant();

            if (text.Contains("phí ship") || text.Contains("ship") || text.Contains("vận chuyển"))
            {
                return "Shop hiện có phí vận chuyển tiêu chuẩn. Nếu đơn hàng đạt mức freeship theo chương trình hiện hành thì hệ thống sẽ tự áp dụng khi thanh toán.";
            }

            if (text.Contains("voucher") || text.Contains("mã giảm giá") || text.Contains("khuyến mãi"))
            {
                return "Bạn có thể vào mục Khuyến mãi để xem các mã đang áp dụng và lưu mã trước khi thanh toán. Chỉ những mã còn hiệu lực và đủ điều kiện mới dùng được.";
            }

            if (text.Contains("người mới") || text.Contains("mới bắt đầu") || text.Contains("học đan"))
            {
                return "Nếu bạn mới bắt đầu, nên chọn loại len dễ thao tác, sợi vừa và kim phù hợp với quy cách sản phẩm. Bạn có thể xem nhóm len sợi cơ bản và phụ kiện đan dành cho người mới trên website.";
            }

            if (text.Contains("kim") || text.Contains("kim đan") || text.Contains("kim móc"))
            {
                return "Khi chọn kim, bạn nên dựa vào độ dày sợi và mục đích sử dụng. Nếu cần, bạn nhắn loại sản phẩm muốn làm, mình sẽ gợi ý dễ hơn.";
            }

            if (text.Contains("đơn hàng") || text.Contains("theo dõi đơn") || text.Contains("đơn của tôi"))
            {
                return "Nếu bạn đã đăng nhập, có thể vào mục Đơn hàng của tôi để theo dõi trạng thái đơn hàng.";
            }

            if (text.Contains("liên hệ") || text.Contains("hotline") || text.Contains("số điện thoại"))
            {
                return "Bạn có thể liên hệ shop qua hotline hiển thị trên website hoặc để lại nội dung ở mục Liên hệ để shop phản hồi.";
            }

            if (text.Contains("sản phẩm nổi bật") || text.Contains("nổi bật"))
            {
                return "Bạn có thể vào mục Nổi bật để xem các sản phẩm shop đang ưu tiên giới thiệu.";
            }

            if (text.Contains("len") || text.Contains("sợi"))
            {
                return "Shop có các dòng len sợi và phụ kiện đan handmade. Bạn có thể vào danh mục Len sợi hoặc mô tả nhu cầu cụ thể để mình gợi ý phù hợp hơn.";
            }

            return "Mình có thể hỗ trợ về sản phẩm len sợi, phụ kiện đan, mã giảm giá, phí ship, đơn hàng và cách chọn đồ phù hợp. Bạn thử hỏi cụ thể hơn nhé.";
        }
    }
}