using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class AddressService : IAddressService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AddressService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<Address> GetByUserId(int userId)
        {
            return _unitOfWork.Addresses.GetByUserId(userId);
        }

        public Address GetById(int id, int userId)
        {
            var address = _unitOfWork.Addresses.GetById(id);
            if (address == null || address.UserId != userId)
                return null;
            return address;
        }

        public Address GetDefaultAddress(int userId)
        {
            return _unitOfWork.Addresses.GetDefaultByUserId(userId);
        }

        public void Create(Address address)
        {
            if (address == null)
                throw new ArgumentNullException(nameof(address));

            if (string.IsNullOrWhiteSpace(address.RecipientName))
                throw new ArgumentException("Họ tên người nhận không được để trống.");

            if (string.IsNullOrWhiteSpace(address.Phone))
                throw new ArgumentException("Số điện thoại không được để trống.");

            if (string.IsNullOrWhiteSpace(address.StreetAddress))
                throw new ArgumentException("Địa chỉ chi tiết không được để trống.");

            var existingList = _unitOfWork.Addresses.Find(a => a.UserId == address.UserId).ToList();
            if (!existingList.Any())
            {
                address.IsDefault = true;
            }
            else if (address.IsDefault)
            {
                foreach (var item in existingList.Where(a => a.IsDefault))
                {
                    item.IsDefault = false;
                    item.UpdatedDate = DateTime.Now;
                    _unitOfWork.Addresses.Update(item);
                }
            }

            address.CreatedDate = DateTime.Now;
            address.UpdatedDate = null;
            _unitOfWork.Addresses.Add(address);
            _unitOfWork.Complete();
        }

        public void Update(Address address, int userId)
        {
            if (address == null)
                throw new ArgumentNullException(nameof(address));

            var existing = _unitOfWork.Addresses.GetById(address.Id);
            if (existing == null || existing.UserId != userId)
                throw new InvalidOperationException("Địa chỉ không tồn tại hoặc không thuộc quyền sở hữu của bạn.");

            existing.RecipientName = address.RecipientName?.Trim();
            existing.Phone = address.Phone?.Trim();
            existing.StreetAddress = address.StreetAddress?.Trim();
            existing.Ward = address.Ward?.Trim();
            existing.District = address.District?.Trim();
            existing.Province = address.Province?.Trim();
            existing.PostalCode = address.PostalCode?.Trim();
            existing.AddressType = string.IsNullOrWhiteSpace(address.AddressType) ? "Home" : address.AddressType.Trim();
            existing.UpdatedDate = DateTime.Now;

            if (address.IsDefault && !existing.IsDefault)
            {
                var others = _unitOfWork.Addresses.Find(a => a.UserId == userId && a.Id != existing.Id && a.IsDefault);
                foreach (var other in others)
                {
                    other.IsDefault = false;
                    other.UpdatedDate = DateTime.Now;
                    _unitOfWork.Addresses.Update(other);
                }
                existing.IsDefault = true;
            }

            _unitOfWork.Addresses.Update(existing);
            _unitOfWork.Complete();
        }

        public void Delete(int id, int userId)
        {
            var existing = _unitOfWork.Addresses.GetById(id);
            if (existing == null || existing.UserId != userId)
                throw new InvalidOperationException("Địa chỉ không tồn tại hoặc không thuộc quyền sở hữu của bạn.");

            bool wasDefault = existing.IsDefault;
            _unitOfWork.Addresses.Remove(existing);
            _unitOfWork.Complete();

            if (wasDefault)
            {
                var nextDefault = _unitOfWork.Addresses.Find(a => a.UserId == userId).OrderBy(a => a.Id).FirstOrDefault();
                if (nextDefault != null)
                {
                    nextDefault.IsDefault = true;
                    nextDefault.UpdatedDate = DateTime.Now;
                    _unitOfWork.Addresses.Update(nextDefault);
                    _unitOfWork.Complete();
                }
            }
        }

        public void SetDefault(int id, int userId)
        {
            var all = _unitOfWork.Addresses.Find(a => a.UserId == userId).ToList();
            var target = all.FirstOrDefault(a => a.Id == id);
            if (target == null)
                throw new InvalidOperationException("Địa chỉ không tồn tại hoặc không thuộc quyền sở hữu của bạn.");

            foreach (var item in all)
            {
                bool shouldBeDefault = item.Id == id;
                if (item.IsDefault != shouldBeDefault)
                {
                    item.IsDefault = shouldBeDefault;
                    item.UpdatedDate = DateTime.Now;
                    _unitOfWork.Addresses.Update(item);
                }
            }
            _unitOfWork.Complete();
        }
    }
}
