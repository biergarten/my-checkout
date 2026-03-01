namespace PaymentGateway.Api.Models.Responses;

public class PostPaymentResponse : PaymentResponse
{
    public IEnumerable<string>? Errors { get; set; }
}
