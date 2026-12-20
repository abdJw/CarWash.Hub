using System.Linq.Expressions;
using CarWash.Hub.Application.Common.Specifications;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>Rows of a site table, optionally filtered, tracked or including soft-deleted ones.</summary>
/// <typeparam name="T">The entity.</typeparam>
/// <remarks>Layer: Application. The site's tables are small; most reads take them whole.</remarks>
public sealed class SiteRowsSpecification<T> : BaseSpecification<T>
    where T : class
{
    /// <summary>Builds the specification.</summary>
    /// <param name="criteria">A filter, or null for every row.</param>
    /// <param name="track">Whether the rows will be changed.</param>
    /// <param name="includeDeleted">Whether soft-deleted rows are included.</param>
    public SiteRowsSpecification(Expression<Func<T, bool>>? criteria = null, bool track = false, bool includeDeleted = false)
    {
        if (criteria is not null)
        {
            AddCriteria(criteria);
        }

        if (track)
        {
            EnableTracking();
        }

        if (includeDeleted)
        {
            IncludeSoftDeleted();
        }
    }
}

/// <summary>The newest rows of a table first, a limited number of them.</summary>
/// <typeparam name="T">The entity.</typeparam>
/// <remarks>Layer: Application.</remarks>
public sealed class SiteNewestSpecification<T> : BaseSpecification<T>
    where T : class
{
    /// <summary>Builds the specification.</summary>
    /// <param name="orderBy">The ordering key, descending.</param>
    /// <param name="take">How many rows.</param>
    /// <param name="criteria">A filter, or null.</param>
    public SiteNewestSpecification(Expression<Func<T, object?>> orderBy, int take, Expression<Func<T, bool>>? criteria = null)
    {
        if (criteria is not null)
        {
            AddCriteria(criteria);
        }

        AddOrderBy(orderBy, descending: true);
        ApplyPaging(0, take);
    }
}
