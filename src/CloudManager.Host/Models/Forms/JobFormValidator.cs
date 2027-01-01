namespace CloudManager.Host.Models.Forms;

using System.Text.RegularExpressions;

using Amazon;

using FluentValidation;

using Mofucat.JobScheduler;

public sealed partial class JobFormValidator : AbstractValidator<JobForm>
{
    public JobFormValidator()
    {
        RuleFor(static x => x.Name)
            .NotEmpty().WithMessage("ジョブ名を入力してください。");
        RuleFor(static x => x.ProfileName)
            .NotEmpty().WithMessage("プロファイルを入力してください。");
        RuleFor(static x => x.RegionName)
            .NotEmpty().WithMessage("リージョンを入力してください。");
        RuleFor(static x => x.Operation)
            .Must(static (form, operation) => JobOperationCatalog.ForService(form.ServiceType).Contains(operation))
            .WithMessage("サービスに対応した操作を選択してください。");
        RuleFor(static x => x.CronExpression)
            .NotEmpty().WithMessage("Cron 式を入力してください。")
            .Must(BeValidCron).WithMessage("Cron 式の形式が正しくないか、実行される日時がありません。");

        RuleFor(static x => x.InstanceId)
            .NotEmpty().WithMessage("EC2 インスタンス ID を入力してください。")
            .Must(static x => String.IsNullOrEmpty(x) || InstanceIdPattern().IsMatch(x)).WithMessage("EC2 インスタンス ID の形式が正しくありません。")
            .When(static x => x.Operation is JobOperation.Ec2Start or JobOperation.Ec2Stop or JobOperation.Ec2Reboot);
        RuleFor(static x => x.DbInstanceId)
            .NotEmpty().WithMessage("RDS DB インスタンス ID を入力してください。")
            .Must(static x => BeNameOrArn(x, RdsNamePattern(), "rds", "db:")).WithMessage("RDS DB インスタンス ID の形式が正しくありません。")
            .When(static x => x.Operation is JobOperation.RdsStart or JobOperation.RdsStop);
        RuleFor(static x => x.Cluster)
            .NotEmpty().WithMessage("ECS クラスター名を入力してください。")
            .Must(static x => BeNameOrArn(x, EcsNamePattern(), "ecs", "cluster/")).WithMessage("ECS クラスター名の形式が正しくありません。")
            .When(static x => x.Operation == JobOperation.EcsUpdateDesiredCount);
        RuleFor(static x => x.ServiceName)
            .NotEmpty().WithMessage("ECS サービス名を入力してください。")
            .Must(static x => BeNameOrArn(x, EcsNamePattern(), "ecs", "service/")).WithMessage("ECS サービス名の形式が正しくありません。")
            .When(static x => x.Operation == JobOperation.EcsUpdateDesiredCount);
        RuleFor(static x => x.DesiredCount)
            .GreaterThanOrEqualTo(0).WithMessage("希望タスク数は 0 以上で入力してください。")
            .When(static x => x.Operation == JobOperation.EcsUpdateDesiredCount);
        RuleFor(static x => x.FunctionName)
            .NotEmpty().WithMessage("Lambda 関数名を入力してください。")
            .Must(static x => BeNameOrArn(x, LambdaNamePattern(), "lambda", "function:")).WithMessage("Lambda 関数名の形式が正しくありません。")
            .When(static x => x.Operation == JobOperation.LambdaInvoke);
        RuleFor(static x => x.DistributionId)
            .NotEmpty().WithMessage("ディストリビューション ID を入力してください。")
            .Must(static x => String.IsNullOrEmpty(x) || DistributionIdPattern().IsMatch(x)).WithMessage("ディストリビューション ID の形式が正しくありません。")
            .When(static x => x.Operation == JobOperation.CloudFrontInvalidate);
        RuleFor(static x => x.Paths)
            .NotEmpty().WithMessage("パスを入力してください。")
            .When(static x => x.Operation == JobOperation.CloudFrontInvalidate);
    }

    public Func<object, string, Task<IEnumerable<string>>> ValidateValue => async (model, propertyName) =>
    {
        var result = await ValidateAsync(ValidationContext<JobForm>.CreateWithOptions((JobForm)model, x => x.IncludeProperties(propertyName)));
        return result.IsValid ? [] : result.Errors.Select(static e => e.ErrorMessage);
    };

    private static bool BeNameOrArn(string value, Regex pattern, string service, string resourcePrefix) =>
        String.IsNullOrEmpty(value) || pattern.IsMatch(value) ||
        (Arn.TryParse(value, out var arn) && (arn.Service == service) && arn.Resource.StartsWith(resourcePrefix, StringComparison.Ordinal));

    [GeneratedRegex("\\Ai-(?:[0-9a-f]{8}|[0-9a-f]{17})\\z")]
    private static partial Regex InstanceIdPattern();

    [GeneratedRegex("\\A[A-Za-z](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\\z")]
    private static partial Regex RdsNamePattern();

    [GeneratedRegex("\\A[A-Za-z0-9_-]{1,255}\\z")]
    private static partial Regex EcsNamePattern();

    [GeneratedRegex("\\A(?:[0-9]{12}:function:)?[A-Za-z0-9_-]{1,64}(?::[A-Za-z0-9_$-]+)?\\z")]
    private static partial Regex LambdaNamePattern();

    [GeneratedRegex("\\A[A-Z0-9]{1,32}\\z")]
    private static partial Regex DistributionIdPattern();

    private static bool BeValidCron(string expression) =>
        CronExpression.TryParse(expression, out var cron) && (cron.GetNextOccurrence(DateTimeOffset.UtcNow) is not null);
}
