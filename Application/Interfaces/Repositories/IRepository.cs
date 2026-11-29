using System.Linq.Expressions;

namespace Application.Interfaces.Repositories;

// Jenerik Repository: Tüm tablolar için ortak olan Ekle/Sil/Getir işlemleri
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<IEnumerable<T>> GetAllAsync();
    // Özel sorgular yazabilmek için (Örn: Sadece aktif talepleri getir)
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}