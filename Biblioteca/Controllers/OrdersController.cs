using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Models;

public class OrdersController : Controller
{
    private readonly LibraryContext _context;

    public OrdersController(LibraryContext context)
    {
        _context = context;
    }

    // GET: ORDERS
    public async Task<IActionResult> Index(int? customerId)
    {
        var orders = _context.Order
            .Include(o => o.Customer)
            .Include(o => o.Book)
            .AsNoTracking()
            .AsQueryable();

        if (customerId.HasValue)
        {
            orders = orders.Where(o => o.CustomerID == customerId);
        }

        ViewData["CustomerID"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name),
            "CustomerID", "Name", customerId);

        return View(await orders
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync());
    }

    // GET: ORDERS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var order = await _context.Order
            .Include(o => o.Customer)
            .Include(o => o.Book)
            .FirstOrDefaultAsync(m => m.OrderID == id);

        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    // GET: ORDERS/Create
    public IActionResult Create()
    {
        ViewData["CustomerID"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name),
            "CustomerID", "Name");

        ViewData["BookID"] = new SelectList(
            _context.Book.OrderBy(b => b.Title),
            "ID", "Title");

        return View(new Order
        {
            OrderDate = DateTime.Today
        });
    }

    // POST: ORDERS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("CustomerID,BookID,OrderDate")] Order order)
    {
        if (ModelState.IsValid)
        {
            _context.Add(order);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewData["CustomerID"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name),
            "CustomerID", "Name", order.CustomerID);

        ViewData["BookID"] = new SelectList(
            _context.Book.OrderBy(b => b.Title),
            "ID", "Title", order.BookID);

        return View(order);
    }

    // GET: ORDERS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var order = await _context.Order.FindAsync(id);

        if (order == null)
        {
            return NotFound();
        }

        ViewData["CustomerID"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name),
            "CustomerID", "Name", order.CustomerID);

        ViewData["BookID"] = new SelectList(
            _context.Book.OrderBy(b => b.Title),
            "ID", "Title", order.BookID);

        return View(order);
    }

    // POST: ORDERS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id,
        [Bind("OrderID,CustomerID,BookID,OrderDate")] Order order)
    {
        if (id != order.OrderID)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(order);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!OrderExists(order.OrderID))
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

        ViewData["CustomerID"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name),
            "CustomerID", "Name", order.CustomerID);

        ViewData["BookID"] = new SelectList(
            _context.Book.OrderBy(b => b.Title),
            "ID", "Title", order.BookID);

        return View(order);
    }

    // GET: ORDERS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var order = await _context.Order
            .Include(o => o.Customer)
            .Include(o => o.Book)
            .FirstOrDefaultAsync(m => m.OrderID == id);

        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    // POST: ORDERS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var order = await _context.Order.FindAsync(id);

        if (order != null)
        {
            _context.Order.Remove(order);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool OrderExists(int? orderid)
    {
        return _context.Order.Any(e => e.OrderID == orderid);
    }
}