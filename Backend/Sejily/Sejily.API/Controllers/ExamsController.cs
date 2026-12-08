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
    private readonly IExamExplanationService _explanations;


    public ExamsController(IExamDetailsService details, IExamExplanationService explanations)
    {
        _details = details;
        _explanations = explanations;
    }


    // GET api/exams/{examFileId}: the full page state the Flutter app polls while processing.     
    [HttpGet("{examFileId:int}")]
    [EnableRateLimiting(RateLimitingExtensions.General)]
    public async Task<IActionResult> Get(int examFileId, CancellationToken cancellationToken)
    {
        var response = await _details.GetAsync(examFileId, ActiveUserId(), cancellationToken);


        return response is null ? NotFound() : Ok(response);
    }                                                                                                                                                                                           

    // POST api/exams/{examFileId}/explain: the "explain this result" action. The
    // outcome mapping follows the Flutter contract: 404 for a file that is not this
    // account's verified file, 409 EXPLAIN_NOT_AVAILABLE with the current reason code
    // when the button is not Enabled, 409 EXPLAIN_IN_PROGRESS for a concurrent call,
    // 503 for a technical failure, 200 with the stored or fresh terminal result.
    // Error bodies are { code, errors[] } as in the Flutter contract.
    [HttpPost("{examFileId:int}/explain")]
    [EnableRateLimiting(RateLimitingExtensions.ExamExplain)]
    public async Task<IActionResult> Explain(int examFileId, CancellationToken cancellationToken)
    {
        var result = await _explanations.ExplainAsync(examFileId, ActiveUserId(), cancellationToken);

        return result.Outcome switch
        {
            ExplainOutcome.NotFound => NotFound(),
            ExplainOutcome.InProgress => Conflict(new
            {
                code = "EXPLAIN_IN_PROGRESS",
                errors = new[] { "هناك طلب شرح آخر قيد التنفيذ لنفس الملف." }
            }),
            ExplainOutcome.NotAvailable => Conflict(new
            {
                code = "EXPLAIN_NOT_AVAILABLE",
                errors = new[] { result.NotAvailableMessage ?? "تعذر توليد الشرح حاليًا." },
                reasonCode = result.NotAvailableReasonCode
            }),
            ExplainOutcome.TechnicalFailure => StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                code = "EXPLAIN_TEMPORARILY_UNAVAILABLE",
                errors = new[] { "تعذر توليد الشرح حاليًا، حاول مرة أخرى." }
            }),
            _ => Ok(result.Response!)
        };
    }


    private int ActiveUserId() =>
        User.GetActiveUserId()
        ?? throw new InvalidOperationException("The active account id is missing from the token.");
}