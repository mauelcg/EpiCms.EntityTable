# Omnicell.EntityTable.Abstractions

Provider-independent contracts for configurable database-backed entity tables:
source definitions, column/schema models, query parameters, paging/filter
responses, a registry, and a connection-factory abstraction.

Source registration validates identifiers used to construct SQL and ensures
configured date/status/search columns are part of the declared columns. Hosts
provide the actual database connection factory and request authorization.
