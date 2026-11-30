using FluentValidation;
using PaymentLedger.Application.Common;

namespace PaymentLedger.Application.Reports;

internal sealed class PeriodicReportQueryValidator : AbstractValidator<PeriodicReportQuery>
{
    public PeriodicReportQueryValidator()
    {
        RuleFor(query => query.Period).IsInEnum();
    }
}

internal sealed class AccountStatementQueryValidator : AbstractValidator<AccountStatementQuery>
{
    public AccountStatementQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PagedQuery.MaxPageSize);
    }
}
