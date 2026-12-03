using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to one VirtFusion Control Server. Each method is one documented endpoint. A clear, final
/// refusal comes back as a failed result; every answer that leaves the outcome unknown is thrown as a
/// <see cref="VirtFusionApiException"/>. Ids are VirtFusion's numeric ids, all greater than zero.
/// </summary>
internal interface IVirtFusionApi
{
    /// <summary>
    /// Checks that the token is accepted (<c>GET /connect</c>).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or <see cref="VirtFusionFailure.AccessDenied"/>.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult> ConnectAsync(CancellationToken ct);

    /// <summary>
    /// Reads one page of every server on the Control Server (<c>GET /servers</c>, short form).
    /// </summary>
    /// <param name="page">The page number, from 1.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionPage<VirtFusionServerSummary>>> ListServersAsync(int page, CancellationToken ct);

    /// <summary>
    /// Reads a server (<c>GET /servers/{serverId}</c>).
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or <see cref="VirtFusionFailure.NotFound"/>.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionServer>> GetServerAsync(int serverId, CancellationToken ct);

    /// <summary>
    /// Reads every server a user owns (<c>GET /servers/user/{userId}</c>).
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The servers, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<IReadOnlyList<VirtFusionServerSummary>>> ListUserServersAsync(int userId, CancellationToken ct);

    /// <summary>
    /// Creates a server and allocates its addresses, without building it (<c>POST /servers</c>).
    /// </summary>
    /// <param name="server">The package, the owner, the hypervisor group and the IPv4 count.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created server, or a refusal (<see cref="VirtFusionFailure.Rejected"/> for a request VirtFusion refuses).</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionServer>> CreateServerAsync(VirtFusionNewServer server, CancellationToken ct);

    /// <summary>
    /// Renames a server (<c>PUT /servers/{serverId}/modify/name</c>).
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="name">The new name, 3 to 60 characters.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult> RenameServerAsync(int serverId, string name, CancellationToken ct);

    /// <summary>
    /// Installs an operating system template on a server that was created and never built
    /// (<c>POST /servers/{serverId}/build</c>). VirtFusion generates the root password and returns it in this answer
    /// only. The owner is not emailed.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="templateId">The operating system template id.</param>
    /// <param name="name">The server name, sent again so the build keeps it.</param>
    /// <param name="sshKeyIds">The ids of the SSH keys to install; empty for none.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server and its generated root password, or a refusal (<see cref="VirtFusionFailure.Locked"/> for a server that cannot be built in its state).</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionBuiltServer>> BuildServerAsync(
        int serverId,
        int templateId,
        string name,
        IReadOnlyList<int> sshKeyIds,
        CancellationToken ct);

    /// <summary>
    /// Deletes a server now (<c>DELETE /servers/{serverId}</c>, no delay).
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <see cref="VirtFusionFailure.NotFound"/>, or <see cref="VirtFusionFailure.Locked"/> in Do Not Disturb mode.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult> DeleteServerAsync(int serverId, CancellationToken ct);

    /// <summary>
    /// Queues a power action (<c>POST /servers/{serverId}/power/...</c>).
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="action">The action.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <see cref="VirtFusionFailure.NotFound"/>, or <see cref="VirtFusionFailure.Locked"/> for a suspended server or one with tasks pending.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult> PowerAsync(int serverId, VirtFusionPowerAction action, CancellationToken ct);

    /// <summary>
    /// Queues a suspension (<c>POST /servers/{serverId}/suspend</c>), without a reason, so nothing of the host's records
    /// is written to the Control Server.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <see cref="VirtFusionFailure.Conflict"/> when already suspended, or <see cref="VirtFusionFailure.Locked"/> with tasks pending.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult> SuspendServerAsync(int serverId, CancellationToken ct);

    /// <summary>
    /// Queues the end of a suspension (<c>POST /servers/{serverId}/unsuspend</c>).
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, <see cref="VirtFusionFailure.Conflict"/> when not suspended or a suspension is still scheduled, or <see cref="VirtFusionFailure.Locked"/> with tasks pending.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult> UnsuspendServerAsync(int serverId, CancellationToken ct);

    /// <summary>
    /// Queues a reset of the root password (<c>POST /servers/{serverId}/resetPassword</c> for the user <c>root</c>,
    /// without email). VirtFusion chooses the password.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The password that will be set, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionGeneratedPassword>> ResetRootPasswordAsync(int serverId, CancellationToken ct);

    /// <summary>
    /// Moves a server to another package, every resource following the package (<c>PUT /servers/{serverId}/package/{packageId}</c>).
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="packageId">The package id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a refusal (<see cref="VirtFusionFailure.Locked"/> for a suspended server).</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult> ChangePackageAsync(int serverId, int packageId, CancellationToken ct);

    /// <summary>
    /// Reads the monthly traffic of a server (<c>GET /servers/{serverId}/traffic</c>).
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The traffic, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionTraffic>> GetTrafficAsync(int serverId, CancellationToken ct);

    /// <summary>
    /// Finds the user a relation string links (<c>GET /users/{relation}/byExtRelation?relStr=true</c>).
    /// </summary>
    /// <param name="relation">The relation string.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or <see cref="VirtFusionFailure.NotFound"/>.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionUser>> FindUserAsync(string relation, CancellationToken ct);

    /// <summary>
    /// Reads a user by id (<c>GET /users/{userId}</c>).
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or <see cref="VirtFusionFailure.NotFound"/>.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionUser>> GetUserAsync(int userId, CancellationToken ct);

    /// <summary>
    /// Creates a user without emailing it its credentials (<c>POST /users</c>).
    /// </summary>
    /// <param name="user">The name, the email address and the relation string.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or a refusal (<see cref="VirtFusionFailure.Conflict"/> when the email address is taken).</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionUser>> CreateUserAsync(VirtFusionNewUser user, CancellationToken ct);

    /// <summary>
    /// Reads the SSH keys of a user (<c>GET /ssh_keys/user/{userId}</c>).
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The keys, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<IReadOnlyList<VirtFusionSshKey>>> ListSshKeysAsync(int userId, CancellationToken ct);

    /// <summary>
    /// Adds an SSH public key to a user (<c>POST /ssh_keys</c>).
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="name">The display name of the key.</param>
    /// <param name="publicKey">The public key text.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The key, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionSshKey>> AddSshKeyAsync(int userId, string name, string publicKey, CancellationToken ct);

    /// <summary>
    /// Generates single-use login tokens that sign a user into the client area and open a server
    /// (<c>POST /users/{relation}/serverAuthenticationTokens/{serverId}?relStr=true</c>).
    /// </summary>
    /// <param name="relation">The relation string of the server's owner.</param>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The link, or a refusal (<see cref="VirtFusionFailure.Rejected"/> without a commercial licence).</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<VirtFusionConsoleLink>> CreateLoginLinkAsync(string relation, int serverId, CancellationToken ct);

    /// <summary>
    /// Reads every server package (<c>GET /packages</c>, unpaged).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The packages, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<IReadOnlyList<VirtFusionPackage>>> ListPackagesAsync(CancellationToken ct);

    /// <summary>
    /// Reads every enabled operating system template, all pages (<c>GET /media/templates?enabled=true</c>).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The templates, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the pages do not end within the bound.</exception>
    Task<VirtFusionResult<IReadOnlyList<VirtFusionTemplate>>> ListTemplatesAsync(CancellationToken ct);

    /// <summary>
    /// Reads the ids of the templates a package may be built with
    /// (<c>GET /media/templates/fromServerPackageSpec/{packageId}</c>).
    /// </summary>
    /// <param name="packageId">The package id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The template ids, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    Task<VirtFusionResult<IReadOnlyList<int>>> ListPackageTemplateIdsAsync(int packageId, CancellationToken ct);

    /// <summary>
    /// Reads every hypervisor group, all pages (<c>GET /compute/hypervisors/groups</c>).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The groups, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the pages do not end within the bound.</exception>
    Task<VirtFusionResult<IReadOnlyList<VirtFusionHypervisorGroup>>> ListHypervisorGroupsAsync(CancellationToken ct);
}
