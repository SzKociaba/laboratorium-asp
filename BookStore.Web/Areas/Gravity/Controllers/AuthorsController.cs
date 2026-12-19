using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using BookStore.Web.Gravity.Data;
using BookStore.Web.Gravity.Models;

namespace BookStore.Web.Areas.Gravity.Controllers
{
    [Area("Gravity")]
    public class AuthorsController : Controller
    {
        private readonly GravityContext _context;

        public AuthorsController(GravityContext context)
        {
            _context = context;
        }

        // GET: Gravity/Authors
        // Lab 5 zadanie 1: stronicowanie, wyszukiwanie i liczba książek (COUNT w SQL, bez wczytywania kolekcji)
        public async Task<IActionResult> Index(int page = 1, string? search = null)
        {
            const int pageSize = 20;
            IQueryable<Author> q = _context.Authors.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(a => EF.Functions.Like(a.AuthorName!, $"%{search.Trim()}%"));
            var total = await q.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
            var items = await q
                .OrderBy(a => a.AuthorName).ThenBy(a => a.AuthorId)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(a => new AuthorListItem(a.AuthorId, a.AuthorName, a.Books.Count))
                .ToListAsync();
            ViewBag.Search = search;
            return View(new BookStore.Web.Models.PagedResult<AuthorListItem>(items, page, pageSize, total));
        }

        // GET: Gravity/Authors/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var author = await _context.Authors
                .FirstOrDefaultAsync(m => m.AuthorId == id);
            if (author == null)
            {
                return NotFound();
            }

            return View(author);
        }

        // GET: Gravity/Authors/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Gravity/Authors/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AuthorId,AuthorName")] Author author)
        {
            if (ModelState.IsValid)
            {
                _context.Add(author);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(author);
        }

        // GET: Gravity/Authors/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var author = await _context.Authors.FindAsync(id);
            if (author == null)
            {
                return NotFound();
            }
            return View(author);
        }

        // POST: Gravity/Authors/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("AuthorId,AuthorName")] Author author)
        {
            if (id != author.AuthorId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(author);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AuthorExists(author.AuthorId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(author);
        }

        // GET: Gravity/Authors/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var author = await _context.Authors
                .FirstOrDefaultAsync(m => m.AuthorId == id);
            if (author == null)
            {
                return NotFound();
            }

            return View(author);
        }

        // POST: Gravity/Authors/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var author = await _context.Authors.FindAsync(id);
            if (author != null)
            {
                _context.Authors.Remove(author);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AuthorExists(int id)
        {
            return _context.Authors.Any(e => e.AuthorId == id);
        }
    }
}
