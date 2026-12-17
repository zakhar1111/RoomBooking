# Hotel and room rules

These are the inventory sandbox policies for task #14. They complement the
booking rules; they do not establish production hotel policies.

## Identity and ownership

- Hotel and Room are separate aggregate boundaries. Hotel does not load or mutate
  a collection of all its rooms. Room references Hotel and RoomType by positive
  integer identity. IDs remain zero until persistence assigns them.
- A room cannot move to another hotel through the domain API. Its HotelId remains
  fixed after creation. Referenced record existence and compatibility of a room
  type with its hotel must be checked by the application/persistence layer.
- Room numbers must be unique within a hotel, including across floors. Different
  hotels may reuse a number. Both registration and renumbering require external
  uniqueness coordination; the Room object alone cannot prevent concurrent
  duplicates. Reservation overlaps are also an external consistency requirement.

## Hotel details

- Create hotels with a nonblank name and address. Leading/trailing whitespace is
  removed; internal whitespace and case are preserved. Addresses remain plain text.
- Rename and ChangeAddress follow the same rules as creation. Repeating the same
  valid value is allowed. Rejected updates preserve both identity and details.
- Structured address validation is deferred. No public setter changes identity.

## Room identification and configuration

- RoomNumberDetails is an immutable value object. Number is a positive integer;
  alphanumeric identifiers such as 101A are unsupported in this sandbox.
- Floor is an integer: zero is ground level, negative numbers are basement levels,
  and positive numbers are above ground. No building-specific floor limits exist.
- Room.Create requires valid identification, positive hotel/type references, and
  defined housekeeping/operational states. The caller selects the initial states;
  there are no implicit defaults. All four valid state combinations are allowed.
- Renumbering (including changing floor) and changing type are allowed in either
  operational or housekeeping state. Repeating a valid configuration is allowed.
  These operations do not change HotelId, room identity, or status.
- Occupancy, active bookings, and hotel floor/type compatibility are not consulted
  by this sandbox model. Future restrictions require an explicit policy.

## Room transitions

| Operation | Required current state | Result | Other condition |
| --- | --- | --- | --- |
| MarkAsCleaned | Dirty | Clean | Operational status unchanged |
| MarkAsDirty | Clean | Dirty | Operational status unchanged |
| MarkAsInService | OutOfService | InService | Housekeeping status unchanged |
| MarkAsOutOfService | InService | OutOfService | Housekeeping status unchanged |

Repeated status operations are rejected without changes. A dirty room may be out
of service, and cleaning is allowed while out of service. Returning to service does
not imply cleanliness. Readiness for an arrival requires evaluating both conditions;
date-based reservation availability is separate.

## Persistence and tests

Required values are initialized by constructors; there is no unused parameterless
constructor solely for EF. EF mapping and materialization remain a separate task.

The domain test project covers creation, mutation guards, rejected-operation
atomicity, independent room conditions, identification equality, and API access.
Run `dotnet test RoomBooking.sln --configuration Release` without a database.
