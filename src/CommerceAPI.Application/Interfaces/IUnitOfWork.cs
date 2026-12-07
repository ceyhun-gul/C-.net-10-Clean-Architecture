namespace CommerceAPI.Application.Interfaces;

public interface IUnitOfWork

{
    Task<int> SaveChangesAsync();
}