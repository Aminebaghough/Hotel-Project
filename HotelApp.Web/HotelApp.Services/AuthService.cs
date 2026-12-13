using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using HotelApp.Core.Records;
using Microsoft.Extensions.Logging;

namespace HotelApp.Services;

/// <summary>
/// Service d'authentification et d'inscription client avec hachage BCrypt (Section 2.7 &amp; 3.3 du rapport).
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly IClientRepository _clientRepository;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IClientRepository clientRepository, ILogger<AuthService> logger)
    {
        _clientRepository = clientRepository;
        _logger = logger;
    }

    public (bool Success, string Message, Client? Client) InscrireClient(
        string nom,
        string prenom,
        string email,
        string motDePasse,
        string? telephone,
        string? adresse,
        string? cinPasseport)
    {
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom) || string.IsNullOrWhiteSpace(email))
        {
            return (false, "Le nom, le prénom et l'e-mail sont obligatoires.", null);
        }

        if (string.IsNullOrWhiteSpace(motDePasse) || motDePasse.Length < 6)
        {
            return (false, "Le mot de passe doit contenir au moins 6 caractères.", null);
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (_clientRepository.EmailExists(normalizedEmail))
        {
            return (false, "Un compte existe déjà avec cette adresse e-mail.", null);
        }

        var client = new Client(nom, prenom, normalizedEmail, telephone?.Trim(), adresse?.Trim(), cinPasseport?.Trim())
        {
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(motDePasse),
            Actif = true
        };

        _clientRepository.Add(client);
        _logger.LogInformation("Nouveau client inscrit : {Email} (Id={ClientId}).", client.Email, client.Id);
        return (true, "Compte créé avec succès.", client);
    }

    public (bool Success, string Message, Client? Client) AuthentifierClient(string email, string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(motDePasse))
        {
            return (false, "Veuillez saisir votre e-mail et votre mot de passe.", null);
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var client = _clientRepository.GetByEmail(normalizedEmail);

        if (client is null || !client.Actif)
        {
            _logger.LogWarning("Tentative de connexion échouée (compte inexistant ou inactif) pour {Email}.", normalizedEmail);
            return (false, "E-mail ou mot de passe incorrect.", null);
        }

        var ok = BCrypt.Net.BCrypt.Verify(motDePasse, client.PasswordHash);
        if (!ok)
        {
            _logger.LogWarning("Tentative de connexion échouée (mauvais mot de passe) pour {Email}.", normalizedEmail);
            return (false, "E-mail ou mot de passe incorrect.", null);
        }

        _logger.LogInformation("Connexion réussie pour le client {Email} (Id={ClientId}).", client.Email, client.Id);
        return (true, "Connexion réussie.", client);
    }

    public Client? GetClientById(int id) => _clientRepository.GetById(id);

    public OperationResult MettreAJourProfil(int clientId, string nom, string prenom, string? telephone, string? adresse, string? cinPasseport)
    {
        var client = _clientRepository.GetById(clientId);
        if (client is null)
        {
            return new OperationResult(false, "Client introuvable.");
        }

        client.Nom = nom;
        client.Prenom = prenom;
        client.Telephone = telephone?.Trim();
        client.Adresse = adresse?.Trim();
        client.CinPasseport = cinPasseport?.Trim();

        _clientRepository.Update(client);
        return new OperationResult(true, "Profil mis à jour avec succès.");
    }
}
