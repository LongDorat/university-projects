// Question 21
use("exercise_3");
db.movies.aggregate([
    {
        $project: {
            title: 1,
            languages: 1,
            released: 1,
            runtime: 1,
            directors: 1,
            writers: 1,
            countries: 1,
            imdb: 1,
        },
    },
    { $sort: { "imdb.rating": -1 } },
    { $limit: 5 },
]);

// Question 22
use("exercise_3");
db.movies.aggregate([
    { $unwind: "$countries" },
    { $group: { _id: "$countries", average_run_time: { $avg: "$runtime" } } },
    { $sort: { average_run_time: -1 } },
]);

// Question 23
use("exercise_3");
db.movies.aggregate([
    { $unwind: "$genres" },
    { $group: { _id: "$genres", count: { $sum: 1 } } },
    { $sort: { count: -1 } },
    { $limit: 1 },
    {
        $lookup: {
            from: "movies",
            localField: "_id",
            foreignField: "genres",
            as: "movies",
        },
    },
    { $unwind: "$movies" },
    { $replaceRoot: { newRoot: "$movies" } }
]);
