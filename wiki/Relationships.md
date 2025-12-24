# Relationships

SimpleORMDotNet supports defining relationships between entities using attributes. The source generator automatically creates query methods on the generated set classes, allowing you to navigate between related entities without writing manual SQL.

## Overview

Relationships are declared by applying one of the following attributes to a property:

- `[ManyToOne(typeof(Target))]`
- `[OneToMany(typeof(Target))]`
- `[OneToOne(typeof(Target))]`
- `[ManyToMany(typeof(Target), "join_table")]`

Properties marked with a relationship attribute are **ignored for column mapping** (`IsIgnored = true`). Instead, the generator adds dedicated asynchronous methods to the corresponding `StaticSet<T>` class.

## Conventions

### Foreign‑Key Naming
By default, the generator looks for a foreign‑key property named `TargetEntityName + "Id"` (e.g., `CustomerId` for a relationship to `Customer`). This property must be a scalar column (e.g., `int`, `long`) and must **not** itself carry a relationship attribute.

### Join‑Table Naming (Many‑to‑Many)
The join table name is supplied as the second constructor argument of `[ManyToMany]`. The generator assumes the join table contains two foreign‑key columns named `SourceEntityName + "Id"` and `TargetEntityName + "Id"`.

### Primary‑Key Column
The generator uses the property marked with `[PrimaryKey]` as the primary key. If no primary key is defined, relationship methods will not be generated.

---

## Many‑to‑One

A many‑to‑one relationship is used when many entities of the current type reference a single entity of another type (e.g., many `Order`s belong to one `Customer`).

### Entity Definition

```csharp
public class Order
{
    [PrimaryKey]
    public int Id { get; set; }

    public string Product { get; set; } = "";

    // Foreign‑key column – will be mapped to the database
    public int CustomerId { get; set; }

    // Navigation property – ignored for column mapping
    [ManyToOne(typeof(Customer))]
    public Customer? Customer { get; set; }
}
```

### Generated Method

The `OrderSet_Generated` class receives a method that retrieves the related `Customer` by its foreign‑key value:

```csharp
public async Task<Customer?> GetCustomerByCustomerIdAsync(int foreignKey, CancellationToken ct = default)
{
    return (await FromSqlRawAsync("SELECT * FROM Customer WHERE Id = @p0", new object?[] { foreignKey }, ct)).FirstOrDefault();
}
```

### Usage

```csharp
Order order = await db.Orders.FindAsync(orderId);
if (order != null)
{
    Customer? customer = await db.Orders.GetCustomerByCustomerIdAsync(order.CustomerId);
    // work with customer
}
```

---

## One‑to‑Many

A one‑to‑many relationship is the inverse of many‑to‑one: one entity has a collection of related entities (e.g., one `Customer` has many `Order`s).

### Entity Definition

```csharp
public class Customer
{
    [PrimaryKey]
    public int Id { get; set; }

    public string Name { get; set; } = "";

    // Navigation property – ignored for column mapping
    [OneToMany(typeof(Order))]
    public List<Order> Orders { get; set; } = new();
}
```

### Generated Method

The `CustomerSet_Generated` class receives a method that returns all `Order` records where the foreign key matches the customer’s primary key:

```csharp
public async Task<List<Order>> GetOrdersAsync(int parentId, CancellationToken ct = default)
{
    return await FromSqlRawAsync("SELECT * FROM Order WHERE CustomerId = @p0", new object?[] { parentId }, ct);
}
```

### Usage

```csharp
Customer customer = await db.Customers.FindAsync(customerId);
if (customer != null)
{
    List<Order> orders = await db.Customers.GetOrdersAsync(customer.Id);
    // work with orders
}
```

---

## One‑to‑One

A one‑to‑one relationship links a single entity of one type to a single entity of another type (e.g., a `User` and a `Profile`). The foreign‑key column resides on the source entity (or target entity depending on your design). The generator assumes the foreign‑key column follows the convention `TargetEntityName + "Id"`.

### Entity Definition

```csharp
public class User
{
    [PrimaryKey]
    public int Id { get; set; }

    // Foreign‑key column – will be mapped to the database
    public int ProfileId { get; set; }

    // Navigation property – ignored for column mapping
    [OneToOne(typeof(Profile))]
    public Profile? Profile { get; set; }
}
```

### Generated Method

The `UserSet_Generated` class receives a method that retrieves the related `Profile` by its foreign‑key value:

```csharp
public async Task<Profile?> GetProfileAsync(int foreignKey, CancellationToken ct = default)
{
    return (await FromSqlRawAsync("SELECT * FROM Profile WHERE Id = @p0", new object?[] { foreignKey }, ct)).FirstOrDefault();
}
```

### Usage

```csharp
User user = await db.Users.FindAsync(userId);
if (user != null)
{
    Profile? profile = await db.Users.GetProfileAsync(user.ProfileId);
    // work with profile
}
```

---

## Many‑to‑Many

A many‑to‑many relationship uses a join table to connect two entity types (e.g., `Student` and `Course`). The generator creates a join query based on the supplied join‑table name.

### Entity Definition

```csharp
public class Student
{
    [PrimaryKey]
    public int Id { get; set; }

    public string Name { get; set; } = "";

    [ManyToMany(typeof(Course), "StudentCourse")]
    public List<Course> Courses { get; set; } = new();
}

public class Course
{
    [PrimaryKey]
    public int Id { get; set; }

    public string Title { get; set; } = "";
}
```

### Generated Method

The `StudentSet_Generated` class receives a method that returns all `Course` records linked through the join table:

```csharp
public async Task<List<Course>> GetCoursesAsync(int parentId, CancellationToken ct = default)
{
    string sql = "SELECT t.* FROM Course t INNER JOIN StudentCourse j ON t.Id = j.CourseId WHERE j.StudentId = @p0";
    return await FromSqlRawAsync(sql, new object?[] { parentId }, ct);
}
```

### Usage

```csharp
Student student = await db.Students.FindAsync(studentId);
if (student != null)
{
    List<Course> courses = await db.Students.GetCoursesAsync(student.Id);
    // work with courses
}
```

---

## Limitations & Notes

- **Foreign‑key property required**: For `ManyToOne` and `OneToMany` the foreign‑key column must exist on the appropriate table and follow the naming convention (`TargetEntityName + "Id"`). If the column is named differently, you can use the `[ForeignKey]` attribute (not yet fully implemented).
- **Join‑table assumptions**: The Many‑to‑Many implementation assumes the join‑table columns are named `SourceEntityName + "Id"` and `TargetEntityName + "Id"`. If your schema differs, you will need to adjust the generated SQL manually.
- **One‑to‑One**: The generator creates a method that queries the target entity by its primary key using the foreign‑key value.
- **Cascading operations**: The ORM does **not** automatically cascade inserts, updates, or deletes across relationships. You must manage referential integrity manually or through database constraints.

---

## Further Reading

- [Defining Entities](Defining-Entities.md) – detailed description of all entity‑mapping attributes.
- [Basic CRUD Operations](Basic-CRUD.md) – how to create, read, update, and delete entities, including relationship queries.
- [Complete App Demo](Complete-App-Demo.md) – a full working example that includes a Many‑to‑One relationship.

