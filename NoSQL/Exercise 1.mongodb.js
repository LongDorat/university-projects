// Question 1
use("exercise_1");
db.restaurants.find();

// Question 2 - 4
use("exercise_1");
db.restaurants.find(
    {},
    {
        _id: 0,
        restaurant_id: 1,
        name: 1,
        borough: 1,
        cuisine: 1,
        "address.zipcode": 1,
    },
);

// Question 5 - 7
use("exercise_1");
db.restaurants.find({ borough: "Bronx" }).skip(5).limit(5);

// Question 8
use("exercise_1");
db.restaurants.find({
    grades: {
        $elemMatch: {
            score: { $gt: 90 },
        },
    },
});

// Question 9
use("exercise_1");
db.restaurants.find({
    grades: {
        $elemMatch: {
            score: { $gt: 80, $lt: 100 },
        },
    },
});

// Question 10
use("exercise_1");
db.restaurants.find({
    "address.coord": {
        $lt: -95.754168
    }
});