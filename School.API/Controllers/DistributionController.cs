using Microsoft.AspNetCore.Mvc;
using School.API.Models.DTOs;
using School.API.Services;
using System.Threading.Tasks;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DistributionController : ControllerBase
    {
        private readonly SubjectDistributionService _distributionService;

        public DistributionController(SubjectDistributionService distributionService)
        {
            _distributionService = distributionService;
        }

        /// <summary>
        /// Распределение учителей-предметников
        /// </summary>
        [HttpPost("subject-teachers")]
        public async Task<ActionResult<SubjectDistributionDto>> DistributeSubjectTeachers()
        {
            var result = await _distributionService.DistributeSubjectTeachers();
            return Ok(result);
        }
    }
}