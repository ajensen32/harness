using Harness.Domain.Projects;

namespace Harness.Domain.Delivery;

public sealed record ProjectContext(string Name, string Account, string Knowledge, RepositoryLink[] Repositories,
    string Autonomy = "Supervised", bool AutoReview = false, string[]? Skills = null, bool Paused = false, bool ReuseAnswers = false, DecisionPolicy? Policy = null)
{
    public void Validate()
    {
        Policy?.Validate();
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 100 || Account is null || Account.Length > 100 ||
            Knowledge is null || Knowledge.Length > 12000 || Repositories is null || Repositories.Length > 30 ||
            Autonomy is not ("Supervised" or "Delegated" or "Shadow") ||
            Skills?.Length > 64 || Skills?.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 150) == true)
            throw new DeliveryConflict("Check project name, account, context, skills and autonomy.");
        if (Repositories.Any(r => r == null || !Project.IsRepository(r.Repository) || r.Repository != r.Repository.Trim() ||
            string.IsNullOrWhiteSpace(r.Role) || r.Role.Length > 100 ||
            r.Folder is null || r.Folder.Length > 256 || (r.Folder.Length > 0 && !SafePath(r.Folder))) ||
            Repositories.Select(r => r.Repository).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Repositories.Length)
            throw new DeliveryConflict("Use distinct owner/name repositories with a role and optional relative folder.");
    }

    public static bool SafePath(string path) => !string.IsNullOrWhiteSpace(path) && path.Length <= 350 &&
        !path.Contains('\\') && path.IndexOfAny([':', '*', '?', '"', '<', '>', '|']) < 0 && !path.Any(char.IsControl) &&
        path.Split('/').All(p => p is not ("" or "." or "..") && !p.Equals(".git", StringComparison.OrdinalIgnoreCase));
}
