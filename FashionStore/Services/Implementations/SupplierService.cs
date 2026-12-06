using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class SupplierService : ISupplierService
    {
        private readonly IUnitOfWork _unitOfWork;

        public SupplierService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Supplier GetById(int id)
        {
            return _unitOfWork.Suppliers.GetById(id);
        }

        public IEnumerable<Supplier> GetAll()
        {
            return _unitOfWork.Suppliers.Query(asNoTracking: true)
                .OrderBy(s => s.SupplierName)
                .ToList();
        }

        public IEnumerable<Supplier> GetActiveSuppliers()
        {
            return _unitOfWork.Suppliers.GetActiveSuppliers();
        }

        public void Add(Supplier supplier)
        {
            if (supplier == null)
                throw new ArgumentNullException(nameof(supplier));

            if (string.IsNullOrWhiteSpace(supplier.SupplierCode))
                throw new ArgumentException("Mã nhà cung cấp không được để trống.");

            if (string.IsNullOrWhiteSpace(supplier.SupplierName))
                throw new ArgumentException("Tên nhà cung cấp không được để trống.");

            supplier.SupplierCode = supplier.SupplierCode.Trim().ToUpperInvariant();
            if (_unitOfWork.Suppliers.CodeExists(supplier.SupplierCode))
                throw new InvalidOperationException($"Mã nhà cung cấp '{supplier.SupplierCode}' đã tồn tại.");

            supplier.SupplierName = supplier.SupplierName.Trim();
            supplier.CreatedDate = DateTime.Now;

            _unitOfWork.Suppliers.Add(supplier);
            _unitOfWork.Complete();
        }

        public void Update(Supplier supplier)
        {
            if (supplier == null)
                throw new ArgumentNullException(nameof(supplier));

            var existing = _unitOfWork.Suppliers.GetById(supplier.Id);
            if (existing == null)
                throw new InvalidOperationException("Nhà cung cấp không tồn tại.");

            if (string.IsNullOrWhiteSpace(supplier.SupplierCode))
                throw new ArgumentException("Mã nhà cung cấp không được để trống.");

            var code = supplier.SupplierCode.Trim().ToUpperInvariant();
            if (_unitOfWork.Suppliers.CodeExists(code, supplier.Id))
                throw new InvalidOperationException($"Mã nhà cung cấp '{code}' đã được sử dụng.");

            existing.SupplierCode = code;
            existing.SupplierName = supplier.SupplierName?.Trim();
            existing.ContactName = supplier.ContactName;
            existing.Phone = supplier.Phone;
            existing.Email = supplier.Email;
            existing.Address = supplier.Address;
            existing.TaxCode = supplier.TaxCode;
            existing.Notes = supplier.Notes;
            existing.IsActive = supplier.IsActive;
            existing.UpdatedDate = DateTime.Now;

            _unitOfWork.Suppliers.Update(existing);
            _unitOfWork.Complete();
        }

        public void Delete(int id)
        {
            var existing = _unitOfWork.Suppliers.GetById(id);
            if (existing == null)
                throw new InvalidOperationException("Nhà cung cấp không tồn tại.");

            existing.IsActive = false;
            existing.UpdatedDate = DateTime.Now;
            _unitOfWork.Suppliers.Update(existing);
            _unitOfWork.Complete();
        }
    }
}
