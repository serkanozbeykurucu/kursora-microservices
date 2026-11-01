using AutoMapper;
using Kursora.Notification.Domain.Abstract;

namespace Kursora.Notification.Application.Mappings;

public static class MappingExtensions
{
    public static IMappingExpression<TSource, TDestination> IgnoreAuditFields<TSource, TDestination>(
        this IMappingExpression<TSource, TDestination> expression)
        where TDestination : IEntity
    {
        return expression
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.IsDeleted, options => options.Ignore())
            .ForMember(destination => destination.CreatedAt, options => options.Ignore())
            .ForMember(destination => destination.UpdatedAt, options => options.Ignore())
            .ForMember(destination => destination.CreatedBy, options => options.Ignore())
            .ForMember(destination => destination.UpdatedBy, options => options.Ignore());
    }
}
