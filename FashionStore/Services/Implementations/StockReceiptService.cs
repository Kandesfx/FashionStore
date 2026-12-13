using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class StockReceiptService : IStockReceiptService
    {
        private readonly IUnitOfWork _unitOfWork;

        public StockReceiptService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<StockReceipt> GetAll()
        {
            return _unitOfWork.StockReceipts.GetAllWithSupplier();
        }

        public StockReceipt GetById(int id)
        {
            return _unitOfWork.StockReceipts.GetByIdWithDetails(id);
        }

        public StockReceipt CreateReceipt(StockReceipt receipt, List<StockReceiptDetail> details, bool completeImmediately = true)
        {
            if (receipt == null)
                throw new ArgumentNullException(nameof(receipt));

            if (details == null || !details.Any())
                throw new ArgumentException("Phiếu nhập kho phải có ít nhất một dòng hàng.");

            var supplier = _unitOfWork.Suppliers.GetById(receipt.SupplierId);
            if (supplier == null || !supplier.IsActive)
                throw new InvalidOperationException("Nhà cung cấp không tồn tại hoặc đã ngừng hợp tác.");

            if (string.IsNullOrWhiteSpace(receipt.ReceiptCode))
                receipt.ReceiptCode = "PN-" + DateTime.Now.ToString("yyyyMMddHHmmss");
            else
                receipt.ReceiptCode = receipt.ReceiptCode.Trim().ToUpperInvariant();

            if (_unitOfWork.StockReceipts.CodeExists(receipt.ReceiptCode))
                throw new InvalidOperationException($"Mã phiếu nhập '{receipt.ReceiptCode}' đã tồn tại.");

            foreach (var d in details)
            {
                if (d.Quantity <= 0)
                    throw new ArgumentException("Số lượng nhập phải lớn hơn 0.");
                if (d.UnitCost < 0)
                    throw new ArgumentException("Đơn giá nhập không được âm.");

                d.SubTotal = d.Quantity * d.UnitCost;
            }

            receipt.TotalAmount = details.Sum(d => d.SubTotal);
            receipt.CreatedDate = DateTime.Now;
            if (receipt.ReceiptDate == default(DateTime))
                receipt.ReceiptDate = DateTime.Now;

            receipt.Status = "Draft";
            receipt.Details = details;

            using (var tx = _unitOfWork.BeginTransaction())
            {
                _unitOfWork.StockReceipts.Add(receipt);
                _unitOfWork.Complete();

                if (completeImmediately)
                {
                    ApplyCompletedReceipt(receipt, receipt.ReceivedByUserId);
                }

                tx.Commit();
            }

            return receipt;
        }

        public void CompleteReceipt(int receiptId, int? userId = null)
        {
            var receipt = _unitOfWork.StockReceipts.GetByIdWithDetails(receiptId);
            if (receipt == null)
                throw new InvalidOperationException("Phiếu nhập kho không tồn tại.");

            if (string.Equals(receipt.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Phiếu nhập kho đã hoàn tất trước đó.");

            if (string.Equals(receipt.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Không thể hoàn tất phiếu nhập đã hủy.");

            using (var tx = _unitOfWork.BeginTransaction())
            {
                ApplyCompletedReceipt(receipt, userId ?? receipt.ReceivedByUserId);
                tx.Commit();
            }
        }

        public void CancelReceipt(int receiptId)
        {
            var receipt = _unitOfWork.StockReceipts.GetById(receiptId);
            if (receipt == null)
                throw new InvalidOperationException("Phiếu nhập kho không tồn tại.");

            if (string.Equals(receipt.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Không thể hủy phiếu nhập đã hoàn tất.");

            if (string.Equals(receipt.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Phiếu nhập đã được hủy trước đó.");

            receipt.Status = "Cancelled";
            receipt.UpdatedDate = DateTime.Now;
            _unitOfWork.StockReceipts.Update(receipt);
            _unitOfWork.Complete();
        }

        private void ApplyCompletedReceipt(StockReceipt receipt, int? userId)
        {
            foreach (var detail in receipt.Details)
            {
                var product = _unitOfWork.Products.GetById(detail.ProductId);
                if (product == null)
                    throw new InvalidOperationException($"Sản phẩm #{detail.ProductId} không tồn tại.");

                if (detail.ProductVariantId.HasValue)
                {
                    var variant = _unitOfWork.ProductVariants.GetById(detail.ProductVariantId.Value);
                    if (variant == null || variant.ProductId != product.Id)
                        throw new InvalidOperationException($"Biến thể #{detail.ProductVariantId.Value} không hợp lệ.");

                    variant.Stock += detail.Quantity;
                    variant.UpdatedDate = DateTime.Now;
                    _unitOfWork.ProductVariants.Update(variant);
                }
                else if (_unitOfWork.ProductVariants.Exists(v => v.ProductId == product.Id && v.IsActive))
                {
                    throw new InvalidOperationException($"Sản phẩm '{product.ProductName}' có biến thể. Vui lòng chọn biến thể cụ thể khi nhập kho.");
                }

                // Cập nhật giá vốn bình quân gia quyền khi có đơn giá nhập > 0
                if (detail.UnitCost > 0)
                {
                    if (product.Stock > 0 && product.CostPrice.HasValue && product.CostPrice.Value > 0)
                    {
                        var totalVal = (product.Stock * product.CostPrice.Value) + (detail.Quantity * detail.UnitCost);
                        product.CostPrice = Math.Round(totalVal / (product.Stock + detail.Quantity), 0);
                    }
                    else
                    {
                        product.CostPrice = detail.UnitCost;
                    }
                }

                product.Stock += detail.Quantity;
                product.UpdatedDate = DateTime.Now;
                _unitOfWork.Products.Update(product);

                _unitOfWork.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductId = detail.ProductId,
                    ProductVariantId = detail.ProductVariantId,
                    StockReceiptId = receipt.Id,
                    UnitCost = detail.UnitCost,
                    TransactionType = "Import",
                    Quantity = detail.Quantity,
                    ReferenceCode = receipt.ReceiptCode,
                    Notes = $"Nhập kho theo phiếu {receipt.ReceiptCode}",
                    CreatedByUserId = userId,
                    CreatedDate = DateTime.Now
                });
            }

            receipt.Status = "Completed";
            receipt.UpdatedDate = DateTime.Now;
            _unitOfWork.StockReceipts.Update(receipt);
            _unitOfWork.Complete();
        }
    }
}
