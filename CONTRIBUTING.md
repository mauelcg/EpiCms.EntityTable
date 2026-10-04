# Contributing

- Keep contracts and source validation in `Omnicell.EntityTable.Abstractions`.
- Keep SQL Server-specific query behavior in the Dapper SQL Server adapter.
- Keep authentication, HTTP controllers, current-user resolution, database
  connection ownership, and source configuration in the consuming application.
- Add tests for registry validation and query behavior changes.
- Run the solution tests and packed-package consumer sample before submitting.
- Do not commit secrets or generated `bin/`, `obj/`, test-result, or package
  artifacts.
- Update compatibility and security notes when identifier/query behavior
  changes.
