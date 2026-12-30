using BibliothequeITBS.Data;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Controllers;

public sealed class CatalogueController
{
    private readonly BookRepository books = new();
    private readonly CategoryRepository categories = new();

    // ---------- Livres ----------

    public int CountBooks(string keyword = "", long categoryId = 0, bool onlyAvailable = false) =>
        books.Count(keyword, categoryId, onlyAvailable);

    public List<Book> GetBooks(string keyword = "", long categoryId = 0, int page = 1, int pageSize = 12, bool onlyAvailable = false) =>
        books.Search(keyword, categoryId, page, pageSize, onlyAvailable);

    public Book? GetBook(long id) => books.GetById(id);

    /// <summary>Ajoute (Id = 0) ou modifie (Id > 0) le livre reçu.</summary>
    public void SaveBook(Book book)
    {
        book.Normalize();
        book.Validate();

        if (book.Id == 0)
        {
            books.Insert(book);
            return;
        }

        var current = books.GetById(book.Id) ?? throw new InvalidOperationException("Ce livre n'existe plus.");
        if (book.Copies < current.ActiveLoans)
            throw new InvalidOperationException(
                $"Impossible de descendre à {book.Copies} exemplaire(s) : {current.ActiveLoans} sont actuellement empruntés ou réservés.");
        if (!books.Update(book)) throw new InvalidOperationException("Ce livre n'existe plus.");
    }

    public void SetBookActive(long id, bool active)
    {
        if (!books.SetActive(id, active)) throw new InvalidOperationException("Ce livre n'existe plus.");
    }

    public void DeleteBook(long id)
    {
        var book = books.GetById(id) ?? throw new InvalidOperationException("Ce livre n'existe plus.");
        if (book.ActiveLoans > 0)
            throw new InvalidOperationException("Ce livre est en cours d'emprunt et ne peut pas être supprimé.");
        if (books.CountAllLoans(id) > 0)
            throw new InvalidOperationException(
                "Ce livre a un historique d'emprunts. Mettez son nombre d'exemplaires à jour plutôt que de le supprimer.");
        if (!books.Delete(id)) throw new InvalidOperationException("Ce livre n'existe plus.");
    }

    // ---------- Catégories ----------

    public List<Category> GetCategories() => categories.GetAll();
    public List<Category> GetCategoriesWithCount() => categories.GetAllWithCount();

    public void AddCategory(Category category)
    {
        category.Normalize();
        category.Validate();
        if (categories.NameExists(category.Name, 0)) throw new InvalidOperationException("Cette catégorie existe déjà.");
        categories.Add(category);
    }

    public void RenameCategory(Category category)
    {
        category.Normalize();
        category.Validate();
        if (categories.NameExists(category.Name, category.Id)) throw new InvalidOperationException("Cette catégorie existe déjà.");
        if (!categories.Update(category)) throw new InvalidOperationException("Cette catégorie n'existe plus.");
    }

    public void DeleteCategory(long id)
    {
        if (!categories.DeleteIfEmpty(id))
            throw new InvalidOperationException("Cette catégorie contient des livres ou n'existe plus : elle ne peut pas être supprimée.");
    }
}