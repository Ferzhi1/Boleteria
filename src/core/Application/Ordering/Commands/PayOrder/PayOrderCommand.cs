using Application.Common.Exceptions;
using Application.Common.Messaging;
using Application.Interfaces;
using Application.Interfaces.Ordering;
using Application.Interfaces.Services;
using Application.Ordering.DTOs;
using AutoMapper;
using Domain.Common;
using Domain.Ordering.Entities;
using FluentValidation;
using MediatR;

namespace Application.Ordering.Commands.PayOrder;

public sealed record PayOrderCommand(Guid OrderId, string PaymentMethodToken) : ICommand<OrderDto>;

public sealed class PayOrderCommandValidator : AbstractValidator<PayOrderCommand>
{
    public PayOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.PaymentMethodToken).NotEmpty().MaximumLength(500);
    }
}

public sealed class PayOrderCommandHandler : IRequestHandler<PayOrderCommand, OrderDto>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPaymentGateway _paymentGateway;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IMapper _mapper;

    public PayOrderCommandHandler(
        IOrderRepository orderRepository,
        IPaymentGateway paymentGateway,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMapper mapper)
    {
        _orderRepository = orderRepository;
        _paymentGateway = paymentGateway;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _mapper = mapper;
    }

    public async Task<OrderDto> Handle(PayOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        var payment = await _paymentGateway.ChargeAsync(
            order.Id, order.TotalAmount, request.PaymentMethodToken, cancellationToken);

        if (!payment.Succeeded || string.IsNullOrWhiteSpace(payment.PaymentReference))
        {
            throw new DomainException(
                payment.ErrorMessage ?? "El pago fue rechazado por la pasarela.", "payment_failed");
        }

        order.MarkAsPaid(payment.PaymentReference, _dateTimeProvider.UtcNow);

        _orderRepository.Update(order);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return _mapper.Map<OrderDto>(order);
    }
}
