using SlackServer.Services;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService();
builder.Services.AddHostedService<SlackListenerService>();

var host = builder.Build();
host.Run();
