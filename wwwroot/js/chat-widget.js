document.addEventListener("DOMContentLoaded", function () {
    const chatToggleBtn = document.getElementById("chatToggleBtn");
    const chatCloseBtn = document.getElementById("chatCloseBtn");
    const chatPanel = document.getElementById("chatPanel");
    const chatForm = document.getElementById("chatForm");
    const chatInput = document.getElementById("chatInput");
    const chatMessages = document.getElementById("chatMessages");

    if (!chatToggleBtn || !chatPanel || !chatForm || !chatInput || !chatMessages) {
        return;
    }

    chatToggleBtn.addEventListener("click", function () {
        chatPanel.classList.remove("d-none");
        setTimeout(() => chatInput.focus(), 100);
    });

    if (chatCloseBtn) {
        chatCloseBtn.addEventListener("click", function () {
            chatPanel.classList.add("d-none");
        });
    }

    document.querySelectorAll(".chat-suggestion-btn").forEach(function (button) {
        button.addEventListener("click", function () {
            const text = button.innerText.trim();
            handleUserMessage(text);
        });
    });

    chatForm.addEventListener("submit", function (e) {
        e.preventDefault();

        const message = chatInput.value.trim();
        if (!message) return;

        handleUserMessage(message);
        chatInput.value = "";
    });

    function handleUserMessage(message) {
        addMessage(message, "user");

        setTimeout(function () {
            const reply = getBotReply(message);
            addMessage(reply, "bot");
        }, 450);
    }

    function addMessage(text, sender) {
        const messageWrap = document.createElement("div");
        messageWrap.className = "chat-message " + sender;

        const bubble = document.createElement("div");
        bubble.className = "chat-bubble";
        bubble.innerText = text;

        messageWrap.appendChild(bubble);
        chatMessages.appendChild(messageWrap);

        chatMessages.scrollTop = chatMessages.scrollHeight;
    }

    function normalizeText(text) {
        return (text || "")
            .toLowerCase()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/g, "d")
            .trim();
    }

    function hasAny(text, keywords) {
        return keywords.some(keyword => text.includes(keyword));
    }

    function getBotReply(message) {
        const text = normalizeText(message);

        // ===== CHÀO HỎI =====
        if (hasAny(text, ["xin chao", "chao", "hello", "hi", "alo"])) {
            return "Chào bạn, Kita Assistant có thể hỗ trợ nhanh về sản phẩm len sợi, phụ kiện đan móc, phí ship, mã giảm giá, thanh toán và đơn hàng. Bạn cần mình hỗ trợ nội dung nào?";
        }

        // ===== NGƯỜI MỚI =====
        if (hasAny(text, ["nguoi moi", "moi bat dau", "moi tap moc", "nen mua gi", "bat dau mua gi"])) {
            return "Nếu bạn mới bắt đầu đan móc, bạn nên chọn len cotton dễ móc, kim móc cơ bản và vài phụ kiện như kim khâu len, đánh dấu mũi, kéo nhỏ. Bạn có thể bắt đầu với các sản phẩm đơn giản như móc hoa, móc thú bông nhỏ hoặc túi len mini.";
        }

        // ===== TƯ VẤN CHỌN LEN =====
        if (hasAny(text, ["tu van chon len", "chon len", "loai len", "len nao", "nen dung len"])) {
            return "Bạn nên chọn len theo sản phẩm muốn làm. Len cotton thường phù hợp móc túi, áo, khăn hoặc đồ trang trí. Len thú phù hợp làm thú bông, móc khóa hoặc sản phẩm mềm xù. Nếu bạn nói rõ muốn làm món gì, shop sẽ dễ tư vấn loại len phù hợp hơn.";
        }

        // ===== KIM MÓC =====
        if (hasAny(text, ["kim moc", "co kim", "kim co nao", "size kim", "dung kim nao"])) {
            return "Cỡ kim móc thường chọn theo độ dày của len. Len nhỏ dùng kim nhỏ, len dày dùng kim lớn hơn. Khi xem sản phẩm, bạn có thể kiểm tra phần mô tả hoặc nhắn shop để được gợi ý size kim phù hợp với loại len bạn chọn.";
        }

        // ===== PHÍ SHIP =====
        if (hasAny(text, ["phi ship", "ship bao nhieu", "van chuyen", "freeship", "mien phi ship", "giao hang"])) {
            return "Phí ship sẽ phụ thuộc vào địa chỉ nhận hàng và đơn vị vận chuyển. Khi bạn nhập thông tin giao hàng ở bước thanh toán, hệ thống sẽ hiển thị phí vận chuyển dự kiến. Nếu đơn hàng đủ điều kiện freeship theo chương trình khuyến mãi, ưu đãi sẽ được áp dụng khi thanh toán.";
        }

        // ===== MÃ GIẢM GIÁ =====
        if (hasAny(text, ["ma giam gia", "voucher", "khuyen mai", "giam gia", "ma uu dai", "coupon"])) {
            return "Bạn có thể xem các mã ưu đãi tại mục Khuyến mãi. Một số mã có thể dùng trực tiếp khi thanh toán, một số mã cần đăng nhập để lưu vào kho mã trước khi áp dụng. Bạn nhớ kiểm tra điều kiện sử dụng như giá trị đơn tối thiểu và hạn dùng của mã.";
        }

        // ===== CÁCH ĐẶT HÀNG =====
        if (hasAny(text, ["cach dat hang", "dat hang nhu the nao", "mua hang", "cach mua", "them gio hang"])) {
            return "Để đặt hàng, bạn chọn sản phẩm cần mua, chọn phân loại nếu có, thêm vào giỏ hàng, kiểm tra số lượng rồi bấm đặt hàng. Sau đó nhập thông tin nhận hàng, chọn phương thức thanh toán và xác nhận đơn.";
        }

        // ===== THANH TOÁN =====
        if (hasAny(text, ["thanh toan", "tra tien", "cod", "chuyen khoan", "bank", "ngan hang"])) {
            return "Shop hỗ trợ thanh toán khi nhận hàng và chuyển khoản ngân hàng. Bạn có thể chọn phương thức phù hợp ở bước thanh toán. Sau khi xác nhận đơn, hệ thống sẽ lưu thông tin đơn hàng để shop xử lý và cập nhật trạng thái.";
        }

        // ===== TRA CỨU / THEO DÕI ĐƠN =====
        if (hasAny(text, ["tra cuu don", "theo doi don", "xem don hang", "kiem tra don", "trang thai don", "don hang cua toi"])) {
            return "Bạn có thể tra cứu đơn hàng bằng mã đơn và số điện thoại đã dùng khi đặt hàng. Vào trang Giỏ hàng, chọn Tra cứu đơn hàng, sau đó nhập thông tin để xem trạng thái xử lý, thanh toán và giao hàng.";
        }

        // ===== QUÊN MÃ ĐƠN =====
        if (hasAny(text, ["quen ma don", "mat ma don", "khong nho ma don", "quen ma", "ma don dau"])) {
            return "Nếu bạn quên mã đơn, vui lòng liên hệ shop qua mục Liên hệ, chatbot hoặc hotline. Nhân viên có thể hỗ trợ kiểm tra đơn dựa trên số điện thoại, tên người nhận hoặc thời gian đặt hàng gần đúng.";
        }

        // ===== ĐỔI TRẢ =====
        if (hasAny(text, ["doi tra", "tra hang", "hoan tien", "doi hang", "loi san pham", "giao sai"])) {
            return "Shop hỗ trợ kiểm tra đổi trả trong các trường hợp như giao sai sản phẩm, sản phẩm bị lỗi hoặc có vấn đề trong quá trình vận chuyển. Bạn nên liên hệ shop sớm và gửi kèm hình ảnh sản phẩm để được hỗ trợ nhanh hơn.";
        }

        // ===== THỜI GIAN GIAO HÀNG =====
        if (hasAny(text, ["bao lau nhan", "thoi gian giao", "may ngay", "khi nao nhan", "giao bao lau"])) {
            return "Thời gian giao hàng phụ thuộc vào địa chỉ nhận hàng. Khu vực nội thành thường nhận nhanh hơn, các tỉnh xa có thể mất thêm thời gian vận chuyển. Khi đơn được xử lý, shop sẽ cập nhật trạng thái để bạn tiện theo dõi.";
        }

        // ===== LIÊN HỆ NHÂN VIÊN =====
        if (hasAny(text, ["nhan vien", "gap nhan vien", "tu van vien", "lien he shop", "hotline", "goi shop"])) {
            return "Bạn có thể liên hệ shop qua mục Liên hệ hoặc hotline hiển thị trên website. Khi có nhân viên trực, shop sẽ phản hồi chi tiết hơn về sản phẩm, đơn hàng hoặc vấn đề bạn đang gặp.";
        }

        // ===== ĐỊA CHỈ SHOP =====
        if (hasAny(text, ["dia chi", "shop o dau", "cua hang o dau", "den shop"])) {
            return "Thông tin địa chỉ cửa hàng được hiển thị ở phần cuối website. Bạn có thể xem mục Bản đồ cửa hàng hoặc liên hệ shop trước khi ghé để được hỗ trợ chính xác hơn.";
        }

        // ===== TỒN KHO =====
        if (hasAny(text, ["con hang", "het hang", "ton kho", "san pham con khong"])) {
            return "Bạn có thể xem tình trạng kho ngay trên trang chi tiết sản phẩm. Nếu sản phẩm gần hết hoặc chưa rõ phân loại còn hàng hay không, bạn có thể nhắn shop để được kiểm tra nhanh.";
        }

        // ===== DEFAULT =====
        return "Mình chưa hiểu rõ câu hỏi này. Bạn có thể hỏi về: cách đặt hàng, thanh toán, phí ship, mã giảm giá, tra cứu đơn hàng, quên mã đơn, đổi trả hoặc tư vấn chọn len. Bạn nhập lại cụ thể hơn giúp mình nhé.";
    }
});