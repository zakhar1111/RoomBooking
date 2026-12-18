// The database will still need to persist the relationship. When EF mapping is
// implemented, a join table can store it.
// A database join table does not require a corresponding public domain class.
// This definition is retained as a reference for future persistence mapping.
// RoomType currently manages the relationship through its FeatureIds collection.

// namespace RoomBooking.Domain.Entities;
//
// public class RoomTypeFeature
// {
//     public int Id { get; set; }
//     public int RoomTypeId { get; set; } // FK
//     public int FeatureId { get; set; } // FK
// }
