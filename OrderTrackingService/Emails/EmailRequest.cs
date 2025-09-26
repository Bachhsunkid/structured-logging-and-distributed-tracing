namespace OrderTrackingService.Emails;

public record EmailRequest(string EmailTo, string Subject, string Body);
