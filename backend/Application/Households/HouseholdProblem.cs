namespace Szamlazo.Application.Households;

public enum HouseholdProblemKind { Invalid, Missing, Forbidden, Conflict }

public sealed class HouseholdProblem(string message, HouseholdProblemKind kind = HouseholdProblemKind.Invalid) : Exception(message)
{
    public HouseholdProblemKind Kind { get; } = kind;
    public static HouseholdProblem Missing() => new("A háztartás vagy a bejegyzés nem érhető el.", HouseholdProblemKind.Missing);
    public static HouseholdProblem Forbidden() => new("Ehhez a művelethez nincs megfelelő háztartási jogosultságod.", HouseholdProblemKind.Forbidden);
}
