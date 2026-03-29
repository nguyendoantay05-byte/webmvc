using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers.Api;

[ApiController]
[Route("api/admin/movies")]
[RequireAppRole(AppRole.Admin)]
public sealed class MoviesApiController(CinemaStore store) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? search, [FromQuery] string? genre, [FromQuery] string status = "all")
    {
        var result = store.GetMoviesForApi(new MovieFilterViewModel
        {
            Search = search,
            Genre = genre,
            Status = status,
            Page = 1,
            PageSize = 100,
        });

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var movie = store.GetMovieById(id);
        return movie is null ? NotFound() : Ok(movie);
    }

    [HttpPost]
    public IActionResult Create([FromBody] MovieApiRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var created = store.CreateMovieFromApi(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, [FromBody] MovieApiRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        return store.UpdateMovieFromApi(id, request) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        return store.DeleteMovie(id) ? NoContent() : NotFound();
    }
}
