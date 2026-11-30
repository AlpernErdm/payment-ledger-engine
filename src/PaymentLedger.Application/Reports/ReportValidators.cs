using FluentValidation;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Common.Validation;

namespace PaymentLedger.Application.Reports;

internal sealed class PeriodicReportQueryValidator : RequestValidator<PeriodicReportQuery>
{
    public PeriodicReportQueryValidator()
    {
        RuleFor(query => query.Period).IsInEnum();
    }
}

internal sealed class AccountStatementQueryValidator : RequestValidator<AccountStatementQuery>
{
    public AccountStatementQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThanOrEqualTo(1);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PagedQuery.MaxPageSize);
    }
}
