using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SitraLand_Api.Data;

#nullable disable

namespace SitraLand_Api.Migrations
{
    [DbContext(typeof(DatabaseContext))]
    [Migration("20261206100000_AddBasketCustomerOwnership")]
    partial class AddBasketCustomerOwnership
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
            // The current model is maintained in DatabaseContextModelSnapshot.
            // Runtime migration execution relies on the explicit Up/Down operations.
        }
    }
}
