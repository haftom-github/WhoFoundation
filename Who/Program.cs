using MediatR;
using Who.Application.Get;
using Who.Application.Services;
using Who.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var assembly = typeof(Program).Assembly;

// custom-------
builder.Services.AddSqlDbServices(builder.Configuration);
builder.Services.AddMediatRConfigurations(assembly);
builder.Services.AddWhoFoundationServices();
//--------------

builder.Services.AddSwaggerGen();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("api/foundation/import", async (IWhoService whoService, CancellationToken cancellationToken) =>
    {
        await whoService.ImportFoundation(cancellationToken);
    })
    .WithName("ImportFoundation");

app.MapGet("api/foundation/{id:guid}",
    async (Guid id, ISender sender, CancellationToken cancellationToken) =>
    {
        var result = await sender.Send(new GetFoundationQuery{ Id = id }, cancellationToken);
        return result;
    }).WithName("GetFoundation");

app.Run();