# Booking rules and sandbox assumptions

These rules describe the current domain implementation. Policies inferred for this
sandbox are identified below; they do not establish production hotel policies.

## Creation and ownership

- Create bookings through `Booking.CreateDraftBooking`. A positive guest reference,
  valid stay dates, and valid guest counts are required. Existence of referenced
  guests, rooms, and extras must be checked outside this in-memory model.
- A draft may have no rooms. Confirmation requires at least one room.
- IDs remain integers. New bookings have ID zero until persistence assigns one.
  Payment calculations reject unassigned booking IDs.
- Call `AddRoom(roomId, pricePerNight)` and `AddExtra(extraId, unitPrice, quantity)`.
  Booking creates its own lines; callers cannot attach an existing line.
- Lines are immutable, and their collections are read-only. Each line retains its
  owner even before IDs exist; its `BookingId` reflects the owner's assigned ID.
  Changing extra quantity replaces the immutable line. RoomId and ExtraId identify
  lines within a booking; separate surrogate line IDs are not currently used.
- Duplicate room IDs and duplicate extra IDs are rejected. Change an existing
  extra's quantity instead of adding another line for the same extra.

## Stay, guests, and lifecycle

The following are sandbox policy choices:

- At least one adult is required; child counts are nonnegative. Capacity limits,
  child age definitions, and guest allocation across rooms are not defined.
- Stays must span at least one calendar night. Nights are the difference between
  checkout and check-in calendar dates; times do not change the nightly charge.
  Dates are interpreted as hotel-local calendar dates, with checkout excluded.
- The lifecycle is Draft → Confirmed → CheckIn → CheckOut. Skipping, reversing,
  or repeating a transition is rejected.
- Dates, guest counts, and room selection may change only in Draft.
- Extras may be added, removed, or have quantities changed in Draft, Confirmed,
  and CheckIn. No such changes are allowed after CheckOut.
- Confirmation does not require payment. Check-in/out timing, cancellation,
  availability holds, and refund eligibility remain undefined.

## Prices and currencies

- Booking currency defaults to CAD for sandbox convenience; another currency can
  be supplied at creation. `TotalPrice` is a Money value containing both amount
  and currency; there is no separate booking currency property. Currency cannot
  change afterward, including when all lines are removed and the total is zero.
- Money is an immutable nonnegative decimal amount with a normalized uppercase
  three-letter currency code. This checks code shape, not membership in an ISO
  currency registry. No conversion is performed.
- Room rates, extra charges, and successful payments counted toward a booking
  must use its currency. Zero charges are allowed. Extra quantities are positive;
  use RemoveExtra instead of setting quantity to zero.
- Agreed prices are supplied when adding lines and cannot be changed externally.
  Updating catalog prices therefore does not change existing booking charges.
- Total = sum(nightly rate × nights) + sum(extra unit price × quantity).
  Every permitted price-affecting mutation updates the total. Calculation and
  validation occur before mutation, including operations that may overflow.
- Extra quantity is the number of chargeable units supplied by the caller. The
  model does not infer per-person, per-night, or per-room quantities.
- Taxes, discounts, and currency-specific rounding are outside this sandbox scope.
  Decimal values are retained without implicit rounding.

## Settlement

- Callers supply complete payment history. Only matching Paid transactions count;
  Authorized, Failed, Created, Canceled, and fully Refunded payments contribute zero.
- Create payments through `Payment.Create(amount, payAt, bookingId, status)` with a
  Money amount and a positive booking reference. Payment properties have private
  setters; callers cannot directly change the amount, booking reference, or status.
  Currency comes from Payment.Amount.Currency, with no separate payment currency
  property or default. Money rejects negative payment amounts at construction.
- Balance due = TotalPrice.Amount − net paid, in TotalPrice.Currency. Balance due
  remains a signed decimal because Money represents nonnegative charges. A negative
  balance represents overpayment.
- Balance at or below zero is FullyPaid. A positive balance with a positive net
  payment is PartiallyPaid; otherwise it is Unpaid. A zero-cost booking is FullyPaid.
- Adding charges can change settlement while earlier transactions remain Paid.
- Partial refunds and payment-provider processing are not implemented.

## External consistency and persistence

Cross-booking overlaps, hotel-scoped room number uniqueness, room ownership by a
hotel, and capacity checks require additional model decisions and application or
persistence coordination. They are not guaranteed by this aggregate alone.

EF mapping is deferred. The current model does not claim that owner references,
immutable lines, and constructors work with convention-only mapping.

## Regression tests

Run the separate xUnit project through the solution:

```powershell
dotnet test .\RoomBooking.sln
```

Tests cover public mutation boundaries, distinct ownership before persistence,
currency compatibility, lifecycle guards, invalid-operation atomicity, totals,
and settlement. Tests simulate persistence assigning IDs using reflection; there
is no public identity setter or database dependency.
