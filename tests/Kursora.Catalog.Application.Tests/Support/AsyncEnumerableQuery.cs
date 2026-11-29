using System.Linq.Expressions;

namespace Kursora.Catalog.Application.Tests.Support;

public class AsyncEnumerableQuery<TElement> : EnumerableQuery<TElement>, IAsyncEnumerable<TElement>, IQueryable<TElement>
{
    public AsyncEnumerableQuery(IEnumerable<TElement> elements) : base(elements)
    {
    }

    public AsyncEnumerableQuery(Expression expression) : base(expression)
    {
    }

    IQueryProvider IQueryable.Provider
    {
        get
        {
            return new AsyncEnumerableQueryProvider();
        }
    }

    public async IAsyncEnumerator<TElement> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        foreach (var element in this.AsEnumerable())
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return element;
        }
    }
}

public class AsyncEnumerableQueryProvider : IQueryProvider
{
    private static readonly IQueryProvider InnerProvider = ((IQueryable)new EnumerableQuery<int>(new List<int>())).Provider;

    public IQueryable CreateQuery(Expression expression)
    {
        var elementType = expression.Type.GetGenericArguments()[0];
        var queryType = typeof(AsyncEnumerableQuery<>).MakeGenericType(elementType);

        return (IQueryable)Activator.CreateInstance(queryType, expression)!;
    }

    public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
    {
        return new AsyncEnumerableQuery<TElement>(expression);
    }

    public object? Execute(Expression expression)
    {
        return InnerProvider.Execute(expression);
    }

    public TResult Execute<TResult>(Expression expression)
    {
        return InnerProvider.Execute<TResult>(expression);
    }
}
