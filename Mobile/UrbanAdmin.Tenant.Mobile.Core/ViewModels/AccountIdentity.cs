using UrbanAdmin.Tenant.Mobile.Core.Models;

namespace UrbanAdmin.Tenant.Mobile.Core.ViewModels;

// 034-ui-flow-polish US2 (FR-016/FR-017): the two lines the Cuenta identity card shows. A tenant sees
// "Apto 502 · Laura Gómez" when the profile loaded, otherwise their username; an admin sees the username.
public static class AccountIdentity
{
    public const string OwnerRole = "ApartmentOwner";
    public const string AdminRole = "Admin";

    public static (string PrimaryLine, string RoleLabel) Build(string? role, string? username, PerfilModel? perfil)
    {
        var name = username?.Trim() ?? string.Empty;
        return role switch
        {
            OwnerRole => (OwnerLine(perfil) ?? name, "Propietario"),
            AdminRole => (name, "Administración"),
            _ => (name, string.Empty),
        };
    }

    // The line under the name: the role, plus the username when the first line is not already it
    // ("Propietario · laura.gomez" in the mockup).
    public static string SecondaryLine(string roleLabel, string? username, string primaryLine)
    {
        var name = username?.Trim() ?? string.Empty;
        if (name.Length == 0 || string.Equals(name, primaryLine, StringComparison.Ordinal))
        {
            return roleLabel;
        }

        return roleLabel.Length == 0 ? name : $"{roleLabel} · {name}";
    }

    // The round badge: first letters of the first two words ("Laura Gómez" -> "LG"), or the first two
    // letters of a single word ("admin" -> "AD").
    public static string Initials(string? name)
    {
        var words = (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var letters = words.Length switch
        {
            0 => string.Empty,
            1 => words[0][..Math.Min(2, words[0].Length)],
            _ => $"{words[0][0]}{words[1][0]}",
        };
        return letters.ToUpperInvariant();
    }

    private static string? OwnerLine(PerfilModel? perfil)
    {
        if (perfil is null)
        {
            return null;
        }

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(perfil.ApartmentNumber))
        {
            parts.Add($"Apto {perfil.ApartmentNumber.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(perfil.OwnerName))
        {
            parts.Add(perfil.OwnerName.Trim());
        }

        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }
}
