using Microsoft.AspNetCore.SignalR.Client;
using SSHell.Shared;

namespace SSHell;

public static class AttackNotifier
{
    private static HubConnection? connection;

    public static async Task InitAsync(string hubUrl)
    {
        try
        {
            connection = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect()
                .Build();
            await connection.StartAsync();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Dashboard unavailable: {ex.Message}");
        }
    }

    public static async Task SendAttackAsync(string ip, TimeSpan sessionTime)
    {
        if (connection?.State != HubConnectionState.Connected)
            return;

        try
        {
            await connection.InvokeAsync("SendAttack", new AttackData(ip, sessionTime));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Session delivery failed: {ex.Message}");
        }
    }
}
