namespace HotelApp.Core.Interfaces;

/// <summary>
/// Contrat générique d'accès aux données (Section 2.3 du rapport).
/// </summary>
public interface IRepository<T> where T : class
{
    IEnumerable<T> GetAll();
    T? GetById(int id);
    int Add(T entity);
    void Update(T entity);
    void Delete(int id);
}
