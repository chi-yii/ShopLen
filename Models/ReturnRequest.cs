using System;
using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class ReturnRequest
    {
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [StringLength(100)]
        public string RequestType { get; set; } = "Đổi hàng";

        [Required]
        [StringLength(200)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        public string? ProofImage { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Chờ xử lý";

        [StringLength(1000)]
        public string? AdminNote { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public DateTime? UpdatedDate { get; set; }

        public Order? Order { get; set; }

        public User? User { get; set; }
        public decimal? RefundAmount { get; set; }

[StringLength(50)]
public string RefundStatus { get; set; } = "Không áp dụng";

[StringLength(100)]
public string? RefundMethod { get; set; }

[StringLength(100)]
public string? RefundBankName { get; set; }

[StringLength(50)]
public string? RefundAccountNumber { get; set; }

[StringLength(100)]
public string? RefundAccountName { get; set; }

[StringLength(100)]
public string? RefundTransactionCode { get; set; }
public bool IsStockRestored { get; set; }

public DateTime? StockRestoredDate { get; set; }

public DateTime? RefundDate { get; set; }
public int? ExchangeProductId { get; set; }

public int? ExchangeProductVariantId { get; set; }

public string? ExchangeProductName { get; set; }

public string? ExchangeSelectedColor { get; set; }

public string? ExchangeSelectedWeight { get; set; }

public string? ExchangeSelectedDimension { get; set; }

public int? ExchangeQuantity { get; set; }

public decimal? ExchangePriceDifference { get; set; }

public string? ExchangeNote { get; set; }

public bool IsExchangeStockProcessed { get; set; }

public DateTime? ExchangeProcessedDate { get; set; }
    }
}