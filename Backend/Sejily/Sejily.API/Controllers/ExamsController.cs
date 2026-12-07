using Microsoft.AspNetCore.Authorization;                                                          
using Microsoft.AspNetCore.Mvc;                                                                    
using Microsoft.AspNetCore.RateLimiting;                                                           
using Sejily.API.Extensions;                                                                       
using Sejily.API.Services.Exams;                                                                   
                                                                                                  
                                                                                                   
namespace Sejily.API.Controllers;                                                                  
                                                                                                  
                                                                                                   
// The patient's exam details page (F7, Spec 8.1). Ownership always follows the ACTIVE             
// account (the patient, or the dependent after switching); a guardian reaches the page            
// through the account switching, so GetActiveUserId() is the patient id of the record.            
// A 404 answers for: unknown id, someone else's file, a file not yet verified,                    
// rejected or expired - the endpoint never reveals whether an id exists.                          
[ApiController]                                                                                    
[Route("api/exams")]                                                                               
[Authorize(Policy = "PatientOnly")]                                                                
public class ExamsController : ControllerBase                                                      
{                                                                                                  
    private readonly IExamDetailsService _details;                                                 
                                                                                                  
                                                                                                   
    public ExamsController(IExamDetailsService details)                                            
    {                                                                                              
        _details = details;                                                                        
    }                                                                                              
                                                                                                  
                                                                                                   
    // GET api/exams/{examFileId}: the full page state the Flutter app polls while processing.     
    [HttpGet("{examFileId:int}")]                                                                  
    [EnableRateLimiting(RateLimitingExtensions.General)]                                           
    public async Task<IActionResult> Get(int examFileId, CancellationToken cancellationToken)      
    {                                                                                              
        var response = await _details.GetAsync(examFileId, ActiveUserId(), cancellationToken);     
                                                                                                  
                                                                                                   
        return response is null ? NotFound() : Ok(response);                                       
    }                                                                                              
                                                                                                  
                                                                                                   
    private int ActiveUserId() =>                                                                  
        User.GetActiveUserId()                                                                     
        ?? throw new InvalidOperationException("The active account id is missing from the token.");
}