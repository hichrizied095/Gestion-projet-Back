using GestionProjet.Dto;
using GestionProjet.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GestionProjet.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BoardColumnsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BoardColumnsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/BoardColumns
        [HttpGet]
        public async Task<ActionResult<IEnumerable<BoardColumn>>> GetColumns()
        {
            return await _context.Columns.ToListAsync();
        }

        // GET: api/BoardColumns/5
        [HttpGet("{id}")]
        public async Task<ActionResult<BoardColumn>> GetBoardColumn(int id)
        {
            var boardColumn = await _context.Columns.FindAsync(id);

            if (boardColumn == null)
            {
                return NotFound();
            }

            return boardColumn;
        }
        [HttpGet("project/{projectId}")]
        public async Task<ActionResult<IEnumerable<BoardColumnDto>>> GetColumnsByProject(int projectId)
        {
            try
            {
                var project = await _context.Projects
                    .Include(p => p.Columns)
                    .FirstOrDefaultAsync(p => p.Id == projectId);

                if (project == null)
                    return NotFound();

                var columns = project.Columns.Select(c => new BoardColumnDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    ProjectId = c.ProjectId
                });

                return Ok(columns);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }


        // PUT: api/BoardColumns/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutBoardColumn(int id, BoardColumn boardColumn)
        {
            if (id != boardColumn.Id)
            {
                return BadRequest();
            }

            _context.Entry(boardColumn).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BoardColumnExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/BoardColumns
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<BoardColumn>> PostBoardColumn(BoardColumn boardColumn)
        {
            _context.Columns.Add(boardColumn);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetBoardColumn", new { id = boardColumn.Id }, boardColumn);
        }

        // DELETE: api/BoardColumns/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBoardColumn(int id)
        {
            var boardColumn = await _context.Columns.FindAsync(id);
            if (boardColumn == null)
            {
                return NotFound();
            }

            _context.Columns.Remove(boardColumn);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool BoardColumnExists(int id)
        {
            return _context.Columns.Any(e => e.Id == id);
        }
    }
}
