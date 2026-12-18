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

## Guest details and contact history

- Guest is a separate profile referenced by Booking.GuestId. Create requires a
  nonblank name, Email, and Phone. Names are trimmed at the edges; internal spacing
  and case are retained. Rename, ChangeEmail, ChangePhone, and UpdateContactDetails
  validate before mutation. Repeating valid values is allowed; identity is stable.
- Email and Phone are sealed immutable value objects with value equality. Email
  trims outer whitespace and uses .NET MailAddress syntax validation for one bare
  address. Display names and embedded whitespace are rejected. The domain part is
  lowercased; local-part case is preserved. No deliverability verification or
  mailbox uniqueness is implied; this is a sandbox syntax policy.
- Phone uses an international-format sandbox policy: explicit leading +, followed
  by 8 to 15 ASCII digits, with the first digit nonzero. Spaces, hyphens, parentheses,
  and periods are ignored as formatting. Local numbers without country codes,
  letters, extensions, and other punctuation are rejected. Country-code assignment,
  actual number validity, and ownership verification are not checked.
- Guest profile changes do not mutate Booking or change its GuestId. Bookings
  contain no historical name/contact snapshot. Looking up their GuestId resolves
  the current profile, including updates. Preserving contact details as they were
  at purchase requires a future explicit snapshot design; it is not guaranteed here.
- Application code checks that a booking's guest reference exists. Domain tests do
  not require persistence or an external email/phone service.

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

## Room type configuration

- RoomType is the owner of its name, area, current base rate, bed configuration,
  and feature selection. It is separate from Hotel, Room, and the reference catalogs.
  Room types are shared catalog definitions in this sandbox; hotel-specific types
  and assignment constraints are deferred.
- Classification remains the fixed Standard/Deluxe/Suite enum and cannot change
  after creation. Name defaults to the classification name, or a custom name can
  be supplied. Names may be renamed; blank names are rejected, outer whitespace is
  trimmed, and global uniqueness is not enforced.
- Size is a positive decimal RoomArea.SquareMeters. Small/Medium/Large labels have
  been replaced by measured area; no arbitrary conversion from labels is assumed.
- ChangeBasePrice accepts nonnegative immutable Money, including zero. A catalog
  currency change is allowed and affects future quotes. Existing BookingRoom lines
  retain the Money supplied at purchase, including currency; they are never repriced
  by catalog changes. Currency matching is enforced when adding rooms to a booking.
- Beds are immutable RoomTypeBed values containing a positive BedTypeId and positive
  quantity, with no independent identity or parent foreign key. AddBed rejects a
  duplicate bed type. ChangeBedQuantity replaces its value; quantity zero is rejected,
  so use RemoveBed. Multiple different bed types are allowed.
- Features are positive FeatureIds owned by RoomType. Duplicate IDs and removal of
  absent entries are rejected. RoomTypeFeature is no longer a domain entity; any
  relational join representation will be an EF mapping concern.
- Bed and feature collections are read-only, and entries cannot be modified outside
  their owner. New room types may have empty configurations, and their last bed or
  feature may be removed: there is no publication/readiness lifecycle in this task.
- All configuration changes are allowed at any time under the sandbox policy. Bed
  and feature reference existence must be checked externally; the aggregate validates
  positive identity values only. Reference catalogs are maintained independently.
- Missing entries, duplicate additions, invalid inputs, and rejected updates leave
  configuration unchanged. IDs remain integers assigned by persistence.

## Reference catalogs and extras

- BedType, Feature, and Extra are independently maintained shared catalogs in this
  sandbox, not children of Hotel or RoomType. Hotel-specific catalogs are deferred.
- Create(id, name, ...) requires a supplied positive integer ID, preserving the
  existing Extra factory convention. The caller allocates unique catalog IDs before
  creation; these factories do not generate identities. This differs from Hotel,
  Room, Guest, and RoomType whose new instances have zero IDs until persistence.
  Catalog IDs cannot be changed through the public API.
- Names must be nonblank and are trimmed at their edges; internal whitespace and
  case are preserved. Rename follows the same validation. Repeating a valid name is
  allowed. Duplicate display names across different identities are allowed; catalog
  references use IDs. Unique-name enforcement would require a separate policy.
- Extra.Price is immutable Money per chargeable unit, with nonnegative amounts
  including zero. ChangePrice may change amount and currency for future purchases.
  BookingExtra.UnitPrice retains the agreed Money and is not updated by the catalog.
- The caller calculates chargeable units: examples include person-nights for
  breakfast, vehicle-nights for parking, consumed units for minibar, and one unit
  for a booking-level privilege. These are examples rather than inferred formulas.
  AddExtra receives the computed positive quantity; no automatic billing calculation
  or pricing-unit enum is introduced here.
- Catalog renames preserve associations. New purchases still require the booking's
  currency to match the offered price. Record existence, unique identity allocation,
  and future deletion restrictions are external consistency concerns.
- No deletion, activation, or retirement lifecycle is introduced. Rejected updates
  preserve existing state. Catalog maintenance does not mutate RoomType or Booking.

## Persistence and tests

Required values are initialized by constructors; there is no unused parameterless
constructor solely for EF. EF mapping and materialization remain a separate task.

The domain test project covers creation, mutation guards, rejected-operation
atomicity, independent room conditions, identification equality, and API access.
Run `dotnet test RoomBooking.sln --configuration Release` without a database.
