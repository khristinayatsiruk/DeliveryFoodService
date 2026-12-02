using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery;

public interface IDeliveryTariffService
{
    IReadOnlyList<DeliveryTariffDto> GetAll();
    Task<DeliveryTariffDto> UpdateAsync(DeliveryType deliveryType, UpdateDeliveryTariffRequest request, CancellationToken cancellationToken = default);
}

public sealed class DeliveryTariffService : IDeliveryTariffService
{
    private readonly IDeliveryTariffRepository _tariffs;
    private readonly IDeliveryTariffProvider _provider;
    private readonly IUnitOfWork _unitOfWork;

    public DeliveryTariffService(IDeliveryTariffRepository tariffs, IDeliveryTariffProvider provider, IUnitOfWork unitOfWork)
    {
        _tariffs = tariffs;
        _provider = provider;
        _unitOfWork = unitOfWork;
    }

    public IReadOnlyList<DeliveryTariffDto> GetAll() => _provider.GetAll().Select(DeliveryTariffDto.From).ToList();

    public async Task<DeliveryTariffDto> UpdateAsync(DeliveryType deliveryType, UpdateDeliveryTariffRequest request, CancellationToken cancellationToken = default)
    {
        if (deliveryType == DeliveryType.Pickup)
        {
            throw new BadRequestException("Pickup is always free and has no tariff to change.");
        }

        var tariff = await _tariffs.GetAsync(deliveryType, cancellationToken)
            ?? throw new NotFoundException("Tariff not found.");

        tariff.BaseFee = request.BaseFee;
        tariff.PerKmFee = request.PerKmFee;
        tariff.ExtraMinutes = request.ExtraMinutes;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _provider.Invalidate();

        return DeliveryTariffDto.From(tariff);
    }
}
