using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SitraLand_Api.Data;

#nullable disable

namespace SitraLand_Api.Migrations
{
    [DbContext(typeof(DatabaseContext))]
    [Migration("20261204100000_ChangeBasketNationalCodeToString")]
    partial class ChangeBasketNationalCodeToString
    {
    }
}