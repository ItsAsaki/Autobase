# AutoBase

A small HTTP API built with C# and .NET for managing vehicle stock across organisations. AutoBase is a learning project focused on building a practical API and getting hands-on experience with HTTP.

## What the API does

The application follows a simple workflow:

1. A user creates an account and logs in.
2. The user creates or joins a workspace.
3. An organisation is set up within the workspace.
4. Vehicles are added to the organisation's stock.
5. Users can list and inspect the vehicles available to an organisation.

## Features

### Accounts

- Register a new account.
- Log in and authenticate users.
- Associate users with workspaces and organisations.

### Workspaces and organisations

- Create a workspace for a team or group of users.
- Create organisations within a workspace.
- Keep vehicle stock associated with the organisation that owns it.

### Vehicle stock

- Add vehicles to an organisation's inventory.
- Retrieve a list of available vehicles.
- Store details such as make, model, registration, and stock status.
- Add operations for editing and removing stock as the project develops.

## Technical approach

- Build the API using .NET controllers and REST conventions.
- Keep the project organised around clear models and API endpoints.
- Start with static, in-memory lists of objects.
- Add validation and useful HTTP error responses.
- Replace in-memory storage with PostgreSQL running in Docker.
- Add a separate NUnit test project.
- Cover important API behaviour and domain logic with unit and integration tests.

## Development roadmap

- [ ] Create the initial .NET API project.
- [ ] Add account and login endpoints.
- [ ] Add workspace and organisation endpoints.
- [ ] Add vehicle stock endpoints.
- [ ] Add request validation and consistent error responses.
- [ ] Introduce PostgreSQL and persistent repositories.
- [ ] Add Docker configuration for local services.
- [ ] Add NUnit unit and integration tests.
- [ ] Document example requests for the main workflows.

## Trying the API

During development, use a REST client to send requests to the API. Start with `POST` requests to create accounts, workspaces, organisations, and stock vehicles, then use `GET` requests to retrieve and inspect the results.

Bruno is an open-source REST client; Insomnia is another option. Save example requests in a collection so they can be rerun as the API changes. A shared collection also makes it easier to demonstrate and test each workflow.

## Contributing

This is primarily a learning project, but suggestions and contributions are welcome. Keep changes small, preserve clear REST conventions, and add or update tests when application behaviour changes.

## AI disclosure

I use AI at work. It's a requirement, not a choice. The rest of my projects will not mention AI work or use disclosure text in the same way.