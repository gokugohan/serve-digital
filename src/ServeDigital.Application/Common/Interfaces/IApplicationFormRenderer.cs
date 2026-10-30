using ServeDigital.Application.Cases.Queries.GetApplicationForm;

namespace ServeDigital.Application.Common.Interfaces;

/// <summary>Prints SERVE's application form SERVE_F_1-3 as a PDF for the applicant to sign.</summary>
public interface IApplicationFormRenderer
{
    byte[] RenderApplicationForm(ApplicationFormData data);
}
